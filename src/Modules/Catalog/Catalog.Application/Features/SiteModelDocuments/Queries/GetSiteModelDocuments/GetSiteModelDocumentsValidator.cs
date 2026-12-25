namespace Catalog.Application.Features.SiteModelDocuments.Queries.GetSiteModelDocuments;

public sealed class GetSiteModelDocumentsValidator : AbstractValidator<GetSiteModelDocumentsQuery>
{
    public GetSiteModelDocumentsValidator() => RuleFor(query => query.ModelId).GreaterThan(0);
}
