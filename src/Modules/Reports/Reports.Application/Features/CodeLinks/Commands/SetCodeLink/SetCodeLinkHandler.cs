using Reports.Application.Features.CodeLinks.Shared;

namespace Reports.Application.Features.CodeLinks.Commands.SetCodeLink;

/// <summary>
/// S-9: checks that the name is in the stored sales and the code in the stored movement, then keeps, changes or
/// deletes the one link of the name key in one save. A repeat sets the same state.
/// </summary>
public sealed class SetCodeLinkHandler(IReportsRepository<CodeLink> links, IReadReportsDbContext db, TimeProvider clock)
    : ICommandHandler<SetCodeLinkCommand, Result<CodeLinkStateDto>>
{
    public async ValueTask<Result<CodeLinkStateDto>> Handle(SetCodeLinkCommand command,
        CancellationToken cancellationToken)
    {
        var name = ReportName.Create(command.Name);
        if (name.IsFailure)
            return name.Error!.ToResult<CodeLinkStateDto>();
        var key = name.Value.Key;
        var salesName = await db.SalesLines.AsNoTracking().Where(line => line.ProductKey == key)
            .Select(line => line.ProductName).FirstOrDefaultAsync(cancellationToken);
        if (salesName is null)
            return CodeLinkErrors.NameNotInSales().ToResult<CodeLinkStateDto>();

        StockCode? code = null;
        if (!string.IsNullOrWhiteSpace(command.Code))
        {
            var parsed = StockCode.Create(command.Code);
            if (parsed.IsFailure)
                return parsed.Error!.ToResult<CodeLinkStateDto>();
            var value = parsed.Value.Value;
            if (!await db.StockRows.AsNoTracking().AnyAsync(row => row.Code == value, cancellationToken))
                return CodeLinkErrors.CodeNotInMovement(value).ToResult<CodeLinkStateDto>();
            code = parsed.Value;
        }

        var now = clock.GetUtcNow();
        var reportName = ReportName.Create(salesName).Value;
        var link = await links.FirstOrDefaultAsync(new CodeLinkByKeySpec(key), cancellationToken);
        if (code is { } chosen)
        {
            if (link is null)
                await links.AddAsync(CodeLink.LinkTo(reportName, chosen, now), cancellationToken);
            else
                link.Relink(chosen, now);
        }
        else if (command.NotProduct)
        {
            if (link is null)
                await links.AddAsync(CodeLink.MarkNotProduct(reportName, now), cancellationToken);
            else
                link.SetNotProduct(now);
        }
        else if (link is not null)
        {
            await links.DeleteAsync(link, cancellationToken);
        }

        try
        {
            await links.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Someone linked the same name at the same moment (unique name key).
            return CodeLinkErrors.LinkedMeanwhile().ToResult<CodeLinkStateDto>();
        }

        return Result.Success(new CodeLinkStateDto(salesName, key, code?.Value, code is null && command.NotProduct));
    }
}
