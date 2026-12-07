using Catalog.Application.Abstractions.Persistence;
using Catalog.Contracts.Pricing;

namespace Catalog.Application.Features.PriceTypes.Queries.GetPriceTypes;

/// <summary>Reads the price types; 1C has about fifteen, so the list has no paging (database rules 1.4).</summary>
public sealed class GetPriceTypesHandler(IReadCatalogDbContext db)
    : IQueryHandler<GetPriceTypesQuery, Result<IReadOnlyList<AdminPriceTypeDto>>>
{
    public async ValueTask<Result<IReadOnlyList<AdminPriceTypeDto>>> Handle(GetPriceTypesQuery query,
        CancellationToken cancellationToken)
    {
        var rows = await db.PriceTypes.AsNoTracking()
            .OrderBy(type => type.Id)
            .Select(type => new { type.Id, type.PriceTypeName, type.Currency })
            .ToListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<AdminPriceTypeDto>>(rows
            .Select(row => new AdminPriceTypeDto(row.Id.Value, row.PriceTypeName, row.Currency.Value))
            .ToArray());
    }
}
