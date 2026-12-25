using BuildingBlocks.Application.Users;
using Content.Application.Shared;
using Content.Application.Abstractions.Integrations;
using Content.Application.Abstractions.Media;
using Content.Application.Features.Articles.Shared;
using Content.Application.Features.Articles.Shared.Reading;
using Content.Application.Features.Articles.Shared.Writing;

namespace Content.Application.Features.Articles.Commands.UpdateArticle;

/// <summary>Replaces the slug, date, publication flag, both texts, and (when sent) the cover of an article.</summary>
public sealed class UpdateArticleHandler(
    IContentRepository<Article> articles,
    IReadContentDbContext db,
    IMediaImageReader images,
    IArticleHtmlSanitizer sanitizer,
    ICurrentUserService currentUser,
    TimeProvider clock)
    : ICommandHandler<UpdateArticleCommand, Result<AdminArticleDetails>>
{
    public async ValueTask<Result<AdminArticleDetails>> Handle(UpdateArticleCommand command, CancellationToken cancellationToken)
    {
        var id = ArticleId.Create(command.ArticleId);
        var article = await articles.FirstOrDefaultAsync(new ArticleWithLegacyCoverByIdSpec(id), cancellationToken);
        if (article is null)
            return Result.NotFound();

        var input = command.Input;
        if (RowVersions.IsStale(input.Version, article.Version))
            return RowVersions.Changed<AdminArticleDetails>();
        var slug = input.Slug!.Trim();
        if (!command.CanEditSeo && ArticleTexts.ChangeSeo(article, slug, input.Texts))
            return ArticleErrors.SeoNotAllowed().ToResult<AdminArticleDetails>();
        if (await ArticleSlugs.IsTakenAsync(db, slug, id, cancellationToken))
            return ArticleSlugs.TakenResult(slug);

        var now = clock.GetUtcNow();
        var editor = ContentEditor.Name(currentUser);
        var updated = article.Update(slug, input.PublishedOn, input.IsPublished,
            ArticleTexts.Sanitized(input.Texts, sanitizer), now, editor);
        if (updated.IsFailure)
            return updated.Error!.ToResult<AdminArticleDetails>();
        var coverError = await ArticleCovers.ApplyAsync(article, input, images, now, editor, cancellationToken);
        if (coverError is not null)
            return coverError.ToResult<AdminArticleDetails>();

        await articles.SaveChangesAsync(cancellationToken);
        return Result.Success(ArticleMapper.ToAdmin(article,
            await ArticleCovers.ViewAsync(images, article, cancellationToken)));
    }
}
