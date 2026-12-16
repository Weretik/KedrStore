using Reports.Application.Features.NameLinks.Shared;

namespace Reports.Application.Features.NameLinks.Commands.LinkName;

/// <summary>R-8: checks that the name is in the reports and the record exists, then keeps the person's choice.</summary>
public sealed class LinkNameHandler(
    IReportsRepository<NameLink> links,
    IReadReportsDbContext db,
    NameDirectories directories,
    TimeProvider clock)
    : ICommandHandler<LinkNameCommand, Result<LinkNameResponse>>
{
    public async ValueTask<Result<LinkNameResponse>> Handle(LinkNameCommand command,
        CancellationToken cancellationToken)
    {
        var name = ReportName.Create(command.Name);
        if (name.IsFailure)
            return name.Error!.ToResult<LinkNameResponse>();
        var key = name.Value.Key;

        var reportName = command.Kind == NameLinkKind.Product
            ? await db.SalesLines.AsNoTracking().Where(line => line.ProductKey == key)
                .Select(line => line.ProductName).FirstOrDefaultAsync(cancellationToken)
            : await db.SalesLines.AsNoTracking().Where(line => line.BuyerKey == key)
                .Select(line => line.BuyerName).FirstOrDefaultAsync(cancellationToken);
        if (reportName is null)
            return NameLinkErrors.NameNotInReports().ToResult<LinkNameResponse>();

        var entry = await directories.For(command.Kind).FindAsync(command.TargetCode.Trim(), cancellationToken);
        if (entry is null)
            return NameLinkErrors.TargetNotFound(command.TargetCode.Trim()).ToResult<LinkNameResponse>();
        var target = LinkTarget.Create(entry.Code, entry.Name);
        if (target.IsFailure)
            return target.Error!.ToResult<LinkNameResponse>();

        var now = clock.GetUtcNow();
        var link = await links.FirstOrDefaultAsync(new NameLinkByKeySpec(command.Kind, key), cancellationToken);
        if (link is null)
        {
            var created = NameLink.CreateManual(command.Kind, ReportName.Create(reportName).Value, target.Value, now);
            if (created.IsFailure)
                return created.Error!.ToResult<LinkNameResponse>();
            link = created.Value;
            await links.AddAsync(link, cancellationToken);
        }
        else
        {
            link.LinkByHand(target.Value, now);
        }

        try
        {
            await links.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // An upload linked the same name at the same moment (unique kind and name key).
            return Result<LinkNameResponse>.Conflict("Цю назву щойно зв'язано. Оновіть сторінку.");
        }

        return Result.Success(new LinkNameResponse(link.Kind == NameLinkKind.Product ? "product" : "buyer",
            link.NameKey, link.TargetCode!, link.TargetName!));
    }
}
