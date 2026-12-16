using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IntegrationTests.TestSupport.Api;
using Microsoft.AspNetCore.Mvc.Testing;
using Reports.Application.Abstractions.Directory;

namespace IntegrationTests.Reports;

/// <summary>
/// Spec reports/001 over HTTP on in-memory stores: upload into the queue and the background processing (R-13), replace,
/// by-month, deviations, name links.
/// </summary>
public sealed class ReportsApiTests
{
    private const string Base = "/api/admin/reports/sales";
    private const string Lock = "CLASS Замок висячий KOS 50 (шт.)";
    private const string Cylinder = "KEDR  циліндр ZINK M60 ZN (30*30) (шт.)";
    private const string Rare = "Рідкісна ручка (шт.)";

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("Manager", HttpStatusCode.Forbidden)]
    [InlineData("Admin", HttpStatusCode.OK)]
    public async Task Reports_AreForTheAdministrator(string? role, HttpStatusCode expected)
    {
        using var factory = ReportsTestHost.Create();
        using var client = role is null ? factory.CreateClient() : factory.CreateClientWithRole(role);

        Assert.Equal(expected, (await client.GetAsync($"{Base}/months")).StatusCode);
    }

    [Fact]
    public async Task Upload_StoresMonth_ReplacesItAgain_AndRefusesBadFiles()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");

        var first = await Upload(factory, admin, "За период с 01.11.26 по 30.11.26",
            ("ОРІОН ТОВ", [(Lock, "3.000    .", "6.99 USD    ."), (Cylinder, "6.000    .", "19.46 USD    .")]));
        var firstMonth = Assert.Single(first.GetProperty("months").EnumerateArray());
        Assert.False(firstMonth.GetProperty("replaced").GetBoolean());
        Assert.Equal(2, firstMonth.GetProperty("lines").GetInt32());
        Assert.Equal("2026-11-01", firstMonth.GetProperty("month").GetString());

        var again = await Upload(factory, admin, "За период с 01.11.26 по 30.11.26",
            ("ОРІОН ТОВ", [(Lock, "5.000    .", "1'453.50 USD    .")]));
        Assert.True(again.GetProperty("months")[0].GetProperty("replaced").GetBoolean());
        Assert.Equal(1, again.GetProperty("lines").GetInt32());

        var months = Json(await admin.GetStringAsync($"{Base}/months"));
        Assert.Equal(1, months.GetArrayLength());
        Assert.Equal(1, months[0].GetProperty("lines").GetInt32());

        using var notExcel = await admin.PostAsync($"{Base}/months",
            ReportsTestHost.File("не таблиця"u8.ToArray(), "x.xlsx"));
        Assert.Equal(HttpStatusCode.BadRequest, notExcel.StatusCode);
        var noPeriod = await Process(factory, admin, await Queue(admin,
            ReportsTestHost.Report("Без періоду", ("ОРІОН ТОВ", [(Lock, "1.000 .", "1 USD")]))));
        Assert.Equal("failed", noPeriod.GetProperty("status").GetString());
        Assert.Contains("періоду", noPeriod.GetProperty("error").GetString());
        Assert.Equal(JsonValueKind.Null, noPeriod.GetProperty("result").ValueKind);

        var uploads = Json(await admin.GetStringAsync($"{Base}/uploads"));
        Assert.Equal(["failed", "done", "done"],
            uploads.EnumerateArray().Select(upload => upload.GetProperty("status").GetString()));
    }

    [Fact]
    public async Task Upload_ReadsEveryTabAsItsOwnMonth_AndRefusesOneMonthOnTwoTabs()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");

        var upload = await Process(factory, admin, await Queue(admin, ReportsTestHost.Workbook(
            ("За период с 01.12.26 по 16.12.26", [("ОРІОН ТОВ", [(Lock, "1.000 .", "2 USD .")])]),
            ("", []),
            ("За период с 01.11.26 по 30.11.26", [("Невідомий покупець", [(Lock, "2.000 .", "4 USD ."), (Rare, "1.000 .", "1 USD .")])]))));
        Assert.Equal("done", upload.GetProperty("status").GetString());
        var body = upload.GetProperty("result");
        Assert.Equal(["2026-11-01", "2026-12-01"],
            body.GetProperty("months").EnumerateArray().Select(month => month.GetProperty("month").GetString()));
        Assert.Equal(3, body.GetProperty("lines").GetInt32());
        Assert.Equal(2, body.GetProperty("products").GetInt32());
        Assert.Equal(1, body.GetProperty("unlinkedProducts").GetInt32());
        Assert.Equal(1, body.GetProperty("unlinkedBuyers").GetInt32());
        Assert.Equal(2, Json(await admin.GetStringAsync($"{Base}/months")).GetArrayLength());

        var twice = await Process(factory, admin, await Queue(admin, ReportsTestHost.Workbook(
            ("За период с 01.10.26 по 31.10.26", [("ОРІОН ТОВ", [(Lock, "1.000 .", "2 USD .")])]),
            ("За период с 01.10.26 по 15.10.26", [("ОРІОН ТОВ", [(Lock, "1.000 .", "2 USD .")])]))));
        Assert.Equal("failed", twice.GetProperty("status").GetString());
        Assert.Contains("двох вкладках", twice.GetProperty("error").GetString());
        Assert.Equal(2, Json(await admin.GetStringAsync($"{Base}/months")).GetArrayLength());
    }

    [Fact]
    public async Task ByMonth_SumsProductsOverBuyers_AndFiltersByBuyer()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");
        await Upload(factory, admin, "За период с 01.10.26 по 31.10.26", ("ОРІОН ТОВ", [(Lock, "2.000 .", "4.66 USD .")]));
        await Upload(factory, admin, "За период с 01.11.26 по 30.11.26",
            ("ОРІОН ТОВ", [(Lock, "3.000 .", "6.99 USD .")]),
            ("Клієнт Два", [(Lock, "1.000 .", "2.33 USD ."), (Cylinder, "1.000 .", "3.24 USD .")]));

        var all = Json(await admin.GetStringAsync($"{Base}/by-month"));
        Assert.Equal(2, all.GetProperty("months").GetArrayLength());
        Assert.Equal(2, all.GetProperty("totalProducts").GetInt32());
        var lockRow = all.GetProperty("products")[0];
        Assert.Equal(Lock, lockRow.GetProperty("productName").GetString());
        Assert.Equal("101", lockRow.GetProperty("productCode").GetString());
        Assert.Equal(6m, lockRow.GetProperty("totalQuantity").GetDecimal());
        Assert.Equal(4m, lockRow.GetProperty("months")[1].GetProperty("quantity").GetDecimal());
        Assert.Equal("USD", lockRow.GetProperty("totalTurnover")[0].GetProperty("currency").GetString());
        // R-11: the chart totals sum every product of the month, not only the page.
        var november = all.GetProperty("monthTotals")[1];
        Assert.Equal("2026-11-01", november.GetProperty("month").GetString());
        Assert.Equal(5m, november.GetProperty("quantity").GetDecimal());
        Assert.Equal(12.56m, november.GetProperty("turnover")[0].GetProperty("amount").GetDecimal());

        var buyers = Json(await admin.GetStringAsync($"{Base}/buyers"));
        Assert.Equal(2, buyers.GetArrayLength());
        var key = buyers.EnumerateArray().Single(buyer => buyer.GetProperty("name").GetString() == "Клієнт Два")
            .GetProperty("key").GetString();
        var two = Json(await admin.GetStringAsync($"{Base}/by-month?buyer={Uri.EscapeDataString(key!)}"));
        Assert.Equal(2, two.GetProperty("totalProducts").GetInt32());
        Assert.Equal(1m, two.GetProperty("products")[0].GetProperty("totalQuantity").GetDecimal());

        var search = Json(await admin.GetStringAsync($"{Base}/by-month?product={Uri.EscapeDataString("ЦИЛІНДР zink")}"));
        Assert.Equal(Cylinder, Assert.Single(search.GetProperty("products").EnumerateArray())
            .GetProperty("productName").GetString());
        Assert.Equal(1m, Assert.Single(search.GetProperty("monthTotals").EnumerateArray())
            .GetProperty("quantity").GetDecimal());
    }

    [Fact]
    public async Task Deviations_CompareMonthWithUsual_AndListRareApart()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");
        foreach (var period in new[] { "01.08.26 по 31.08.26", "01.09.26 по 30.09.26", "01.10.26 по 31.10.26" })
            await Upload(factory, admin, $"За период с {period}",
                ("ОРІОН ТОВ", [(Lock, "10.000 .", "20 USD ."), (Cylinder, "10.000 .", "30 USD .")]));
        await Upload(factory, admin, "За период с 01.11.26 по 30.11.26",
            ("ОРІОН ТОВ", [(Lock, "5.000 .", "10 USD ."), (Cylinder, "20.000 .", "60 USD ."), (Rare, "1.000 .", "9 USD .")]));

        var report = Json(await admin.GetStringAsync($"{Base}/deviations?month=2026-11-15"));
        Assert.Equal(3, report.GetProperty("comparedMonths").GetArrayLength());
        var sagging = Assert.Single(report.GetProperty("sagging").EnumerateArray());
        Assert.Equal(Lock, sagging.GetProperty("name").GetString());
        Assert.Equal(10m, sagging.GetProperty("usual").GetDecimal());
        Assert.Equal(-5m, sagging.GetProperty("difference").GetDecimal());
        Assert.Equal(Cylinder, Assert.Single(report.GetProperty("overNorm").EnumerateArray())
            .GetProperty("name").GetString());
        Assert.Equal(Rare, Assert.Single(report.GetProperty("rare").EnumerateArray())
            .GetProperty("name").GetString());

        var loose = Json(await admin.GetStringAsync($"{Base}/deviations?month=2026-11-01&threshold=60&measure=turnover"));
        Assert.Equal(0, loose.GetProperty("sagging").GetArrayLength());
        Assert.Equal("USD", loose.GetProperty("overNorm")[0].GetProperty("currency").GetString());

        // Owner 2026-12-16: the first stored month is compared with the months after it.
        var first = Json(await admin.GetStringAsync($"{Base}/deviations?month=2026-08-01"));
        Assert.Equal(["2026-09-01", "2026-10-01", "2026-11-01"],
            first.GetProperty("comparedMonths").EnumerateArray().Select(month => month.GetString()));
        Assert.Empty(first.GetProperty("rare").EnumerateArray());

        // R-16: one product by month and the buyers that made the difference.
        var key = sagging.GetProperty("key").GetString();
        var item = Json(await admin.GetStringAsync($"{Base}/deviations/item?month=2026-11-01&key={Uri.EscapeDataString(key!)}"));
        Assert.Equal(Lock, item.GetProperty("name").GetString());
        Assert.Equal(-5m, item.GetProperty("difference").GetDecimal());
        Assert.Equal(10m, item.GetProperty("usualWholeMonth").GetDecimal());
        Assert.Equal(4, item.GetProperty("months").GetArrayLength());
        var part = Assert.Single(item.GetProperty("parts").EnumerateArray());
        Assert.Equal("ОРІОН ТОВ", part.GetProperty("name").GetString());
        Assert.Equal(HttpStatusCode.NotFound,
            (await admin.GetAsync($"{Base}/deviations/item?month=2026-11-01&key=nothing")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{Base}/deviations/item?month=2026-11-01")).StatusCode);

        // R-15: buyers instead of products; the same month last year is not stored.
        var buyers = Json(await admin.GetStringAsync($"{Base}/deviations?month=2026-11-01&subject=buyers&measure=turnover"));
        Assert.Equal("buyers", buyers.GetProperty("subject").GetString());
        Assert.Empty(buyers.GetProperty("sagging").EnumerateArray());
        Assert.Equal("ОРІОН ТОВ", Assert.Single(buyers.GetProperty("overNorm").EnumerateArray())
            .GetProperty("name").GetString());
        Assert.Equal(HttpStatusCode.NotFound,
            (await admin.GetAsync($"{Base}/deviations?month=2026-11-01&base=lastYear")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.GetAsync($"{Base}/deviations?month=2026-11-01&subject=shops")).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Base}/deviations?month=2025-01-01")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.GetAsync($"{Base}/deviations?month=2026-11-01&threshold=1")).StatusCode);
    }

    [Fact]
    public async Task Overview_SumsDollars_ComparesWithLastYear_AndFindsLostAndNewBuyers()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");
        await Upload(factory, admin, "За период с 01.11.25 по 30.11.25",
            ("ОРІОН ТОВ", [(Lock, "1.000 .", "50 USD .")]));
        foreach (var period in new[] { "01.08.26 по 31.08.26", "01.09.26 по 30.09.26", "01.10.26 по 31.10.26" })
            await Upload(factory, admin, $"За период с {period}",
                ("ОРІОН ТОВ", [(Lock, "10.000 .", "100 USD .")]),
                ("Арка Дім", [(Cylinder, "1.000 .", "40 USD .")]));
        await Upload(factory, admin, "За период с 01.11.26 по 30.11.26",
            ("ОРІОН ТОВ", [(Lock, "10.000 .", "150 USD ."), (Cylinder, "1.000 .", "500 грн .")]),
            ("Нова Брама", [(Cylinder, "2.000 .", "30 USD .")]));

        var overview = Json(await admin.GetStringAsync($"{Base}/overview?month=2026-11-20"));
        Assert.Equal(180m, overview.GetProperty("turnover").GetProperty("current").GetDecimal());
        // «Зазвичай» is the four other stored months: (3 × 140 + 50) / 4.
        Assert.Equal(117.5m, overview.GetProperty("turnover").GetProperty("usual").GetDecimal());
        Assert.Equal(50m, overview.GetProperty("turnover").GetProperty("lastYear").GetDecimal());
        Assert.Equal("2025-11-01", overview.GetProperty("lastYearMonth").GetString());
        Assert.Equal(5, overview.GetProperty("months").GetArrayLength());
        Assert.Equal("Арка Дім", Assert.Single(overview.GetProperty("lostBuyers").EnumerateArray())
            .GetProperty("name").GetString());
        Assert.Equal("Нова Брама", Assert.Single(overview.GetProperty("newBuyers").EnumerateArray())
            .GetProperty("name").GetString());
        Assert.Equal(Lock, overview.GetProperty("productDrivers").GetProperty("growth")[0]
            .GetProperty("name").GetString());

        var yoy = Json(await admin.GetStringAsync($"{Base}/overview?month=2026-11-01&base=lastYear"));
        Assert.Equal("lastYear", yoy.GetProperty("base").GetString());
        Assert.Equal(100m, yoy.GetProperty("productDrivers").GetProperty("growth")[0].GetProperty("difference").GetDecimal());

        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Base}/overview?month=2026-01-01")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{Base}/overview")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await factory.CreateClientWithRole("Manager").GetAsync($"{Base}/overview?month=2026-11-01")).StatusCode);
    }

    [Fact]
    public async Task Names_LinkThemselvesByName_AndTheRestByHand()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");
        var upload = await Upload(factory, admin, "За период с 01.11.26 по 30.11.26",
            ("орІон  тов", [(Lock, "1.000 .", "1 USD ."), (Rare, "1.000 .", "1 USD .")]),
            ("Невідомий покупець", [(Cylinder, "1.000 .", "1 USD .")]));
        Assert.Equal(1, upload.GetProperty("unlinkedProducts").GetInt32());
        Assert.Equal(1, upload.GetProperty("unlinkedBuyers").GetInt32());

        var unlinked = Json(await admin.GetStringAsync($"{Base}/name-links?kind=product"));
        Assert.Equal(Rare, Assert.Single(unlinked.GetProperty("items").EnumerateArray()).GetProperty("name").GetString());
        var buyers = Json(await admin.GetStringAsync($"{Base}/name-links?kind=buyer&onlyUnlinked=false"));
        Assert.Equal(2, buyers.GetProperty("total").GetInt32());

        var candidates = Json(await admin.GetStringAsync($"{Base}/name-links/candidates?kind=product&search=103"));
        Assert.Equal("Інший товар (шт.)", candidates[0].GetProperty("name").GetString());

        using var linked = await admin.PutAsJsonAsync($"{Base}/name-links",
            new { kind = "product", name = Rare, targetCode = "103" });
        Assert.Equal(HttpStatusCode.OK, linked.StatusCode);
        Assert.Equal(0, Json(await admin.GetStringAsync($"{Base}/name-links?kind=product"))
            .GetProperty("total").GetInt32());

        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync($"{Base}/name-links",
            new { kind = "buyer", name = "Невідомий покупець", targetCode = "999" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync($"{Base}/name-links",
            new { kind = "buyer", name = "Немає у звітах", targetCode = "000002" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"{Base}/name-links",
            new { kind = "shop", name = Rare, targetCode = "103" })).StatusCode);
    }

    [Fact]
    public async Task BuyerMissingFromAdmin_IsMarked_AndLinksItselfWhenTheClientAppears()
    {
        var clients = ReportsTestHost.Clients.ToList();
        using var factory = ReportsTestHost.Create(clients);
        using var admin = factory.CreateClientWithRole("Admin");
        const string Missing = "ЧП Сидоренко";
        await Upload(factory, admin, "За период с 01.10.26 по 31.10.26", (Missing, [(Lock, "1.000 .", "1 USD .")]));

        using var marked = await admin.PutAsJsonAsync($"{Base}/name-links/not-in-admin", new { name = Missing });
        Assert.Equal(HttpStatusCode.OK, marked.StatusCode);
        using var again = await admin.PutAsJsonAsync($"{Base}/name-links/not-in-admin", new { name = Missing });
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal(0, Json(await admin.GetStringAsync($"{Base}/name-links?kind=buyer")).GetProperty("total").GetInt32());
        var row = Json(await admin.GetStringAsync($"{Base}/name-links?kind=buyer&onlyUnlinked=false"))
            .GetProperty("items")[0];
        Assert.True(row.GetProperty("notInAdmin").GetBoolean());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("targetCode").ValueKind);

        // 1C starts sending the client; the next upload, of any month, links the marked buyer.
        clients.Add(new DirectoryEntry("000900", "ЧП СИДОРЕНКО"));
        var upload = await Upload(factory, admin, "За период с 01.11.26 по 30.11.26", ("ОРІОН ТОВ", [(Lock, "1.000 .", "1 USD .")]));
        Assert.Equal(0, upload.GetProperty("unlinkedBuyers").GetInt32());
        var buyers = Json(await admin.GetStringAsync($"{Base}/name-links?kind=buyer&onlyUnlinked=false&search=сидоренко"));
        var linked = Assert.Single(buyers.GetProperty("items").EnumerateArray());
        Assert.False(linked.GetProperty("notInAdmin").GetBoolean());
        Assert.Equal("000900", linked.GetProperty("targetCode").GetString());

        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync($"{Base}/name-links/not-in-admin",
            new { name = "Немає у звітах" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"{Base}/name-links/not-in-admin",
            new { name = "" })).StatusCode);
    }

    [Fact]
    public async Task UploadKey_LetsAScriptUpload_UntilItIsReplacedOrRevoked()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");
        using var script = factory.CreateClient();
        const string ByKey = "/api/reports/sales/months";
        var report = () => ReportsTestHost.Report("За период с 01.11.26 по 30.11.26",
            ("ОРІОН ТОВ", [(Lock, "1.000 .", "1 USD ."), ("CLASS Корпус замка ЗВ-7-72/55 SN (шт.)", ".", ".")]));

        Assert.False(Json(await admin.GetStringAsync("/api/admin/reports/upload-key")).GetProperty("active").GetBoolean());
        Assert.Equal(HttpStatusCode.Unauthorized, (await script.PostAsync(ByKey, report())).StatusCode);

        using var created = await admin.PostAsync("/api/admin/reports/upload-key", null);
        var key = Json(await created.Content.ReadAsStringAsync()).GetProperty("key").GetString()!;
        var state = Json(await admin.GetStringAsync("/api/admin/reports/upload-key"));
        Assert.True(state.GetProperty("active").GetBoolean());
        Assert.Equal(key[..13], state.GetProperty("prefix").GetString());

        using var upload = new HttpRequestMessage(HttpMethod.Post, ByKey) { Content = report() };
        upload.Headers.Add("X-Reports-Key", key);
        using var queued = await script.SendAsync(upload);
        var body = await queued.Content.ReadAsStringAsync();
        Assert.True(queued.StatusCode == HttpStatusCode.Accepted, body);
        Assert.Equal("key", Json(body).GetProperty("source").GetString());
        var id = Json(body).GetProperty("id").GetString();
        await ReportsTestHost.ProcessUploadsAsync(factory);

        using var status = new HttpRequestMessage(HttpMethod.Get, $"/api/reports/sales/uploads/{id}");
        status.Headers.Add("X-Reports-Key", key);
        using var done = await script.SendAsync(status);
        var processed = Json(await done.Content.ReadAsStringAsync());
        Assert.Equal("done", processed.GetProperty("status").GetString());
        // A product row 1C writes as «.» is no sale and does not stop the upload.
        Assert.Equal(1, processed.GetProperty("result").GetProperty("lines").GetInt32());
        Assert.Equal(HttpStatusCode.Unauthorized, (await script.GetAsync($"/api/reports/sales/uploads/{id}")).StatusCode);
        Assert.NotEqual(JsonValueKind.Null,
            Json(await admin.GetStringAsync("/api/admin/reports/upload-key")).GetProperty("lastUsedAt").ValueKind);

        using var revoked = await admin.DeleteAsync("/api/admin/reports/upload-key");
        Assert.True(revoked.IsSuccessStatusCode);
        using var again = new HttpRequestMessage(HttpMethod.Post, ByKey) { Content = report() };
        again.Headers.Add("X-Reports-Key", key);
        Assert.Equal(HttpStatusCode.Unauthorized, (await script.SendAsync(again)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await factory.CreateClientWithRole("Manager").PostAsync("/api/admin/reports/upload-key", null)).StatusCode);
    }

    /// <summary>Uploads one month, runs the background task and answers the result of the finished upload.</summary>
    private static async Task<JsonElement> Upload(WebApplicationFactory<Program> factory, HttpClient client,
        string period, params (string Buyer, (string Name, string Quantity, string Turnover)[] Products)[] buyers)
    {
        var upload = await Process(factory, client, await Queue(client, ReportsTestHost.Report(period, buyers)));
        Assert.True(upload.GetProperty("status").GetString() == "done", upload.ToString());
        return upload.GetProperty("result");
    }

    /// <summary>R-13: the upload answers 202 «в черзі» at once; nothing is stored yet.</summary>
    private static async Task<string> Queue(HttpClient client, HttpContent file)
    {
        using var response = await client.PostAsync($"{Base}/months", file);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Accepted, body);
        var queued = Json(body);
        Assert.Equal("queued", queued.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, queued.GetProperty("result").ValueKind);
        return queued.GetProperty("id").GetString()!;
    }

    /// <summary>Runs the task «Обробка завантажень продажів» and answers the upload as the admin page sees it.</summary>
    private static async Task<JsonElement> Process(WebApplicationFactory<Program> factory, HttpClient client, string id)
    {
        await ReportsTestHost.ProcessUploadsAsync(factory);
        return Json(await client.GetStringAsync($"{Base}/uploads/{id}"));
    }

    private static JsonElement Json(string body) => JsonDocument.Parse(body).RootElement.Clone();
}
