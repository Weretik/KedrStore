using Reports.Application.Features.NameLinks.Shared;

namespace Reports.Application.Features.NameLinks.Commands.MarkNameNotInAdmin;

/// <summary>
/// R-10: checks that the buyer is in the reports, then keeps the mark on its one name link (created when missing).
/// A repeat changes nothing.
/// </summary>
public sealed class MarkNameNotInAdminHandler(
    IReportsRepository<NameLink> links,
    IReadReportsDbContext db,
    TimeProvider clock)
    : ICommandHandler<MarkNameNotInAdminCommand, Result<MarkNameNotInAdminResponse>>
{
    public async ValueTask<Result<MarkNameNotInAdminResponse>> Handle(MarkNameNotInAdminCommand command,
        CancellationToken cancellationToken)
    {
        var name = ReportName.Create(command.Name);
        if (name.IsFailure)
            return name.Error!.ToResult<MarkNameNotInAdminResponse>();
        var key = name.Value.Key;

        var reportName = await db.SalesLines.AsNoTracking().Where(line => line.BuyerKey == key)
            .Select(line => line.BuyerName).FirstOrDefaultAsync(cancellationToken);
        if (reportName is null)
            return NameLinkErrors.NameNotInReports().ToResult<MarkNameNotInAdminResponse>();

        var now = clock.GetUtcNow();
        var link = await links.FirstOrDefaultAsync(new NameLinkByKeySpec(NameLinkKind.Buyer, key), cancellationToken);
        if (link is null)
        {
            var created = NameLink.CreateNotInAdmin(NameLinkKind.Buyer, ReportName.Create(reportName).Value, now);
            if (created.IsFailure)
                return created.Error!.ToResult<MarkNameNotInAdminResponse>();
            link = created.Value;
            await links.AddAsync(link, cancellationToken);
        }
        else
        {
            var marked = link.MarkNotInAdmin(now);
            if (marked.IsFailure)
                return marked.Error!.ToResult<MarkNameNotInAdminResponse>();
        }

        try
        {
            await links.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // An upload linked the same buyer at the same moment (unique kind and name key).
            return Result<MarkNameNotInAdminResponse>.Conflict("Цього покупця щойно зв'язано. Оновіть сторінку.");
        }

        return Result.Success(new MarkNameNotInAdminResponse(link.NameKey));
    }
}
