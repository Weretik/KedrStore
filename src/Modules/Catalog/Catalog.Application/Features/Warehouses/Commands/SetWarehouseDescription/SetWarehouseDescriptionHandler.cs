using Catalog.Application.Abstractions.Persistence;
using Catalog.Domain.Warehouses;

namespace Catalog.Application.Features.Warehouses.Commands.SetWarehouseDescription;

/// <summary>A target value: repeating the request changes nothing.</summary>
public sealed class SetWarehouseDescriptionHandler(ICatalogRepository<Warehouse> warehouses)
    : ICommandHandler<SetWarehouseDescriptionCommand, Result>
{
    public async ValueTask<Result> Handle(SetWarehouseDescriptionCommand command, CancellationToken cancellationToken)
    {
        var id = WarehouseId.Create(command.WarehouseId);
        if (id.IsFailure)
            return id.Error!.ToResult();
        var warehouse = await warehouses.GetByIdAsync(id.Value, cancellationToken);
        if (warehouse is not { IsActive: true })
            return Result.NotFound();

        var described = warehouse.Describe(command.Description);
        if (described.IsFailure)
            return described.ToResult();
        await warehouses.SaveChangesAsync(cancellationToken);
        return Result.NoContent();
    }
}
