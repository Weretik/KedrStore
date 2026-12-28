using Catalog.Domain.Warehouses;

namespace Catalog.Application.Features.Warehouses.Commands.SetWarehouseDescription;

public sealed class SetWarehouseDescriptionValidator : AbstractValidator<SetWarehouseDescriptionCommand>
{
    public SetWarehouseDescriptionValidator()
    {
        RuleFor(command => command.WarehouseId).NotEmpty().MaximumLength(WarehouseId.MaxLength)
            .WithMessage("Оберіть склад.");
        RuleFor(command => command.Description).MaximumLength(Warehouse.MaxDescriptionLength)
            .WithMessage($"Опис складу — до {Warehouse.MaxDescriptionLength} символів.");
    }
}
