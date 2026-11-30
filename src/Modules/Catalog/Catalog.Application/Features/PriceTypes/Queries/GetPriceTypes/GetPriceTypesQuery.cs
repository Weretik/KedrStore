using Catalog.Contracts.Pricing;

namespace Catalog.Application.Features.PriceTypes.Queries.GetPriceTypes;

/// <summary>Every price type with its currency, by code (spec sales/010 SC-02).</summary>
public sealed record GetPriceTypesQuery : IQuery<Result<IReadOnlyList<AdminPriceTypeDto>>>;
