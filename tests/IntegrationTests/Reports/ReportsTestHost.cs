using System.Net.Http.Headers;
using ClosedXML.Excel;
using IntegrationTests.TestSupport.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reports.Application.Abstractions.Directory;
using Reports.Application.Abstractions.Persistence;
using Reports.Application.Features.Uploads.Queue;
using Reports.Domain.NameLinks;
using Reports.Infrastructure.Persistence;
using Work.Application.Abstractions.Persistence;
using Work.Infrastructure.Persistence;

namespace IntegrationTests.Reports;

/// <summary>The API host on in-memory Reports and Work stores, with fixed Admin products and clients.</summary>
internal static class ReportsTestHost
{
    public static readonly DirectoryEntry[] Products =
    [
        new("101", "CLASS Замок висячий KOS 50 (шт.)"),
        new("102", "KEDR циліндр ZINK M60 ZN (30*30) (шт.)"),
        new("103", "Інший товар (шт.)"),
    ];

    public static readonly DirectoryEntry[] Clients = [new("000001", "ОРІОН ТОВ"), new("000002", "Клієнт Два")];

    /// <param name="clients">The Admin clients; a test adds to the list to show a client 1C sent later.</param>
    public static WebApplicationFactory<Program> Create(List<DirectoryEntry>? clients = null)
    {
        var reports = new ReportsDbContext(new DbContextOptionsBuilder<ReportsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var work = new WorkDbContext(new DbContextOptionsBuilder<WorkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services =>
            {
                services.AddTestRoleAuthentication();
                services.RemoveAll<IReadReportsDbContext>();
                services.RemoveAll<ReportsDbContext>();
                services.AddSingleton(reports);
                services.AddSingleton<IReadReportsDbContext>(reports);
                services.RemoveAll<IReportsChangeTracker>();
                services.AddSingleton<IReportsChangeTracker>(reports);
                services.RemoveAll<IReadWorkDbContext>();
                services.RemoveAll<WorkDbContext>();
                services.AddSingleton(work);
                services.AddSingleton<IReadWorkDbContext>(work);
                services.RemoveAll<INameDirectory>();
                services.AddSingleton<INameDirectory>(new FakeDirectory(NameLinkKind.Product, Products));
                services.AddSingleton<INameDirectory>(new FakeDirectory(NameLinkKind.Buyer, clients ?? [.. Clients]));
            });
        });
    }

    /// <summary>Runs the background task «Обробка завантажень звітів» (R-13) as the tasks job does.</summary>
    public static async Task<string> ProcessUploadsAsync(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ProcessReportUploadsJob>().RunAsync(CancellationToken.None);
    }

    /// <summary>A report file shaped like the 1C export: period, description, header, buyer and product rows, total.</summary>
    public static MultipartFormDataContent Report(string period, params (string Buyer, (string Name, string Quantity, string Turnover)[] Products)[] buyers) =>
        Workbook((period, buyers));

    /// <summary>One file with a tab per month, as Google Sheets downloads the whole table; an empty tab is allowed.</summary>
    public static MultipartFormDataContent Workbook(
        params (string Period, (string Buyer, (string Name, string Quantity, string Turnover)[] Products)[] Buyers)[] tabs)
    {
        using var workbook = new XLWorkbook();
        foreach (var (period, buyers) in tabs)
        {
            var sheet = workbook.AddWorksheet(period.Length == 0 ? "Порожня" : period[..Math.Min(period.Length, 31)]);
            if (period.Length == 0)
                continue;
            Fill(sheet, period, buyers);
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(), "report.xlsx");
    }

    private static void Fill(IXLWorksheet sheet, string period,
        (string Buyer, (string Name, string Quantity, string Turnover)[] Products)[] buyers)
    {
        sheet.Cell(1, 1).Value = period;
        sheet.Cell(2, 1).Value = "По управленческому учету. По товарам из группы \"KEDR\".";
        string[] header = ["Покупатель\\Товар", "Колич.", "Оборот", "Доход с НДС", "Доход %", "Оплачено"];
        for (var column = 0; column < header.Length; column++)
            sheet.Cell(3, column + 1).Value = header[column];

        var row = 4;
        foreach (var (buyer, products) in buyers)
        {
            sheet.Cell(row, 1).Value = buyer;
            sheet.Cell(row, 2).Value = "1.000.";
            sheet.Cell(row, 6).Value = "0";
            row++;
            foreach (var (name, quantity, turnover) in products)
            {
                sheet.Cell(row, 1).Value = name;
                sheet.Cell(row, 2).Value = quantity;
                sheet.Cell(row, 3).Value = turnover;
                row++;
            }
        }

        sheet.Cell(row, 1).Value = "Итого:";
    }

    /// <summary>
    /// A 1C movement report «Ведомость по товарам» (spec reports/003 S-1): one tab per period, its group header and
    /// product rows (name, code, start, in, out, end), then the total.
    /// </summary>
    public static MultipartFormDataContent Movement(
        params (string Period, string Group, (string Name, string Code, decimal Start, decimal In, decimal Out, decimal End)[] Rows)[] tabs)
    {
        using var workbook = new XLWorkbook();
        foreach (var (period, group, rows) in tabs)
        {
            var sheet = workbook.AddWorksheet(period);
            sheet.Cell(1, 1).Value = "Ведомость по товарам";
            sheet.Cell(2, 1).Value = "Одновременно по всем складам.";
            string[] header = ["Товар/Склад/Документ", "Код", "Начальный Остаток", "Приход", "Расход", "Конечный Остаток"];
            for (var column = 0; column < header.Length; column++)
                sheet.Cell(3, column + 1).Value = header[column];
            sheet.Cell(4, 1).Value = group;
            var row = 5;
            foreach (var (name, code, start, @in, @out, end) in rows)
            {
                sheet.Cell(row, 1).Value = name;
                sheet.Cell(row, 2).Value = code;
                sheet.Cell(row, 3).Value = start;
                sheet.Cell(row, 4).Value = @in;
                sheet.Cell(row, 5).Value = @out;
                sheet.Cell(row, 6).Value = end;
                row++;
            }

            sheet.Cell(row, 1).Value = "Итого";
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(), "move.xlsx");
    }

    public static MultipartFormDataContent File(byte[] bytes, string name)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType =
            new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        return new MultipartFormDataContent { { file, "file", name } };
    }

    private sealed class FakeDirectory(NameLinkKind kind, IReadOnlyList<DirectoryEntry> entries) : INameDirectory
    {
        public NameLinkKind Kind => kind;

        public Task<IReadOnlyList<DirectoryEntry>> ListAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult(entries);

        public Task<IReadOnlyList<DirectoryEntry>> SearchAsync(string search, int limit,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<DirectoryEntry>>(entries
                .Where(entry => entry.Code == search || entry.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
                .Take(limit).ToList());

        public Task<DirectoryEntry?> FindAsync(string code, CancellationToken cancellationToken) =>
            Task.FromResult(entries.FirstOrDefault(entry => entry.Code == code));
    }
}
