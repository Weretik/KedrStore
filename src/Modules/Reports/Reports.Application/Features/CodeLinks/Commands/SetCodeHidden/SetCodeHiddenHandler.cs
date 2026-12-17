using Reports.Application.Features.CodeLinks.Shared;

namespace Reports.Application.Features.CodeLinks.Commands.SetCodeHidden;

/// <summary>S-10: the code must be in the stored movement; marking adds the row, unmarking deletes it, in one save.</summary>
public sealed class SetCodeHiddenHandler(
    IReportsRepository<HiddenStockCode> hiddenCodes,
    IReadReportsDbContext db,
    TimeProvider clock)
    : ICommandHandler<SetCodeHiddenCommand, Result<CodeHiddenDto>>
{
    public async ValueTask<Result<CodeHiddenDto>> Handle(SetCodeHiddenCommand command,
        CancellationToken cancellationToken)
    {
        var code = StockCode.Create(command.Code);
        if (code.IsFailure)
            return code.Error!.ToResult<CodeHiddenDto>();
        var value = code.Value.Value;
        if (!await db.StockRows.AsNoTracking().AnyAsync(row => row.Code == value, cancellationToken))
            return CodeLinkErrors.CodeNotInMovement(value).ToResult<CodeHiddenDto>();

        var hidden = await hiddenCodes.FirstOrDefaultAsync(new HiddenStockCodeSpec(value), cancellationToken);
        if (command.Hidden && hidden is null)
            await hiddenCodes.AddAsync(HiddenStockCode.Create(code.Value, clock.GetUtcNow()), cancellationToken);
        else if (!command.Hidden && hidden is not null)
            await hiddenCodes.DeleteAsync(hidden, cancellationToken);

        try
        {
            await hiddenCodes.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Someone marked the same code at the same moment (unique code).
            return CodeLinkErrors.HiddenMeanwhile().ToResult<CodeHiddenDto>();
        }

        return Result.Success(new CodeHiddenDto(value, command.Hidden));
    }
}
