namespace Reports.Application.Abstractions.Persistence;

/// <summary>Read access for queries; writes go through <see cref="IReportsRepository{T}"/>.</summary>
public interface IReadReportsDbContext
{
    DbSet<SalesMonth> SalesMonths { get; }
    DbSet<SalesLine> SalesLines { get; }
    DbSet<NameLink> NameLinks { get; }
    DbSet<SalesUpload> SalesUploads { get; }
    DbSet<StockMonth> StockMonths { get; }
    DbSet<StockRow> StockRows { get; }
    DbSet<StockUpload> StockUploads { get; }
    DbSet<CodeLink> CodeLinks { get; }
    DbSet<HiddenStockCode> HiddenStockCodes { get; }
}
