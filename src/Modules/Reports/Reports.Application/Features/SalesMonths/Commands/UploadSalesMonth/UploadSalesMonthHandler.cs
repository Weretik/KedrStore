using Reports.Application.Abstractions.Files;
using Reports.Application.Features.NameLinks.Shared;

namespace Reports.Application.Features.SalesMonths.Commands.UploadSalesMonth;

/// <summary>
/// Reads and parses the file, creates the month or replaces its lines, links the new names, and saves it all at once
/// (spec reports/001 R-1…R-4, R-7).
/// </summary>
public sealed class UploadSalesMonthHandler(
    IReportsRepository<SalesMonth> months,
    ISalesReportReader reader,
    AutoLinker linker,
    TimeProvider clock)
    : ICommandHandler<UploadSalesMonthCommand, Result<UploadSalesMonthResponse>>
{
    public const string BusyMessage = "Цей місяць саме завантажується. Спробуйте ще раз за хвилину.";

    public async ValueTask<Result<UploadSalesMonthResponse>> Handle(UploadSalesMonthCommand command,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<SalesReportRow> rows;
        await using (var content = command.File.OpenReadStream())
        {
            var read = reader.Read(content);
            if (!read.IsSuccess)
                return Result<UploadSalesMonthResponse>.Invalid(read.ValidationErrors.ToArray());
            rows = read.Value;
        }

        var parsed = SalesReportParser.Parse(rows);
        if (!parsed.IsSuccess)
            return Result<UploadSalesMonthResponse>.Invalid(parsed.ValidationErrors.ToArray());
        var report = parsed.Value;

        var now = clock.GetUtcNow();
        var existing = await months.FirstOrDefaultAsync(new SalesMonthWithLinesSpec(report.Period.Month),
            cancellationToken);
        SalesMonth month;
        if (existing is null)
        {
            var created = SalesMonth.Create(report.Period, command.File.FileName, report.Lines, now);
            if (created.IsFailure)
                return created.Error!.ToResult<UploadSalesMonthResponse>();
            month = created.Value;
            await months.AddAsync(month, cancellationToken);
        }
        else
        {
            var replaced = existing.Replace(report.Period, command.File.FileName, report.Lines, now);
            if (replaced.IsFailure)
                return replaced.Error!.ToResult<UploadSalesMonthResponse>();
            month = existing;
        }

        var products = month.Lines.Select(line => line.Product).DistinctBy(name => name.Key).ToList();
        var buyers = month.Lines.Select(line => line.Buyer).DistinctBy(name => name.Key).ToList();
        var unlinkedProducts = await linker.LinkAsync(NameLinkKind.Product, products, now, cancellationToken);
        var unlinkedBuyers = await linker.LinkAsync(NameLinkKind.Buyer, buyers, now, cancellationToken);

        try
        {
            await months.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Two uploads of one month at once: the unique month or link index, or the replaced lines, stop the second.
            return Result<UploadSalesMonthResponse>.Conflict(BusyMessage);
        }

        return Result.Success(new UploadSalesMonthResponse(
            month.Month, month.PeriodFrom, month.PeriodTo, existing is not null, month.Lines.Count,
            buyers.Count, products.Count, unlinkedProducts, unlinkedBuyers));
    }
}
