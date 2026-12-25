using Content.Application.Features.Articles.Shared;
using Content.Application.Features.Articles.Shared.Writing;
using Content.Application.Features.Articles.Shared.Reading;

namespace Content.Application.Features.Articles.Commands.UpdateArticle;

/// <param name="CanEditSeo">Whether the user may change the address, SEO title and meta description (spec identity/004 R-4).</param>
public sealed record UpdateArticleCommand(long ArticleId, ArticleInput Input, bool CanEditSeo) : ICommand<Result<AdminArticleDetails>>, IArticleInputCommand;
