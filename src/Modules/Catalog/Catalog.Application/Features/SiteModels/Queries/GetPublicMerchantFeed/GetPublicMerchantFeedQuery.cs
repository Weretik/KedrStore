using Catalog.Contracts.SiteModels.Public;

namespace Catalog.Application.Features.SiteModels.Queries.GetPublicMerchantFeed;

/// <summary>Products for the Google Merchant Center feed in the language (spec catalog/013).</summary>
public sealed record GetPublicMerchantFeedQuery(string Lang) : IQuery<Result<PublicMerchantFeedDto>>;
