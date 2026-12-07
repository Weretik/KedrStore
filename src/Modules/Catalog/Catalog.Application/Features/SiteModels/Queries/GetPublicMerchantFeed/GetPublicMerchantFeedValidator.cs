using Catalog.Application.Shared;

namespace Catalog.Application.Features.SiteModels.Queries.GetPublicMerchantFeed;

public sealed class GetPublicMerchantFeedValidator : AbstractValidator<GetPublicMerchantFeedQuery>
{
    public GetPublicMerchantFeedValidator() => RuleFor(query => query.Lang).SupportedLanguage();
}
