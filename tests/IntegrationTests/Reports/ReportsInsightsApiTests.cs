using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IntegrationTests.TestSupport.Api;
using Microsoft.AspNetCore.Mvc.Testing;

namespace IntegrationTests.Reports;

/// <summary>Spec reports/002 over HTTP on in-memory stores: the sales insights over a period of up to two years.</summary>
public sealed class ReportsInsightsApiTests
{
    private const string Base = "/api/admin/reports/sales";
    private const string Lock = "CLASS Замок висячий KOS 50 (шт.)";
    private const string Cylinder = "KEDR  циліндр ZINK M60 ZN (30*30) (шт.)";

    [Fact]
    public async Task YearOverYear_ComparesThePeriodWithLastYearInDollars()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");
        await Upload(factory, admin, "За период с 01.11.25 по 30.11.25", ("ОРІОН ТОВ", [(Lock, "1.000 .", "50 USD .")]));
        await Upload(factory, admin, "За период с 01.11.26 по 30.11.26",
            ("ОРІОН ТОВ", [(Lock, "10.000 .", "150 USD ."), (Cylinder, "1.000 .", "500 грн .")]),
            ("Нова Брама", [(Cylinder, "2.000 .", "30 USD .")]));

        var products = Json(await admin.GetStringAsync($"{Base}/year-over-year?from=2026-11-20&to=2026-11-20"));
        Assert.True(products.GetProperty("period").GetProperty("hasLastYear").GetBoolean());
        Assert.Equal(180m, products.GetProperty("turnover").GetProperty("current").GetDecimal());
        Assert.Equal(50m, products.GetProperty("turnover").GetProperty("base").GetDecimal());
        Assert.Equal(1, products.GetProperty("summary").GetProperty("growth").GetProperty("count").GetInt32());
        Assert.Equal(1, products.GetProperty("summary").GetProperty("new").GetProperty("count").GetInt32());
        var growth = Assert.Single(products.GetProperty("topGrowth").EnumerateArray());
        Assert.Equal((Lock, "101", 100m), (growth.GetProperty("name").GetString(), growth.GetProperty("code").GetString(),
            growth.GetProperty("difference").GetDecimal()));
        Assert.Equal(2, products.GetProperty("total").GetInt32());

        var newBuyers = Json(await admin.GetStringAsync(
            $"{Base}/year-over-year?from=2026-11-01&to=2026-11-30&subject=buyers&group=new"));
        var row = Assert.Single(newBuyers.GetProperty("rows").EnumerateArray());
        Assert.Equal("Нова Брама", row.GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("percent").ValueKind);
        Assert.Equal("2026-11-01", row.GetProperty("months")[0].GetProperty("month").GetString());
    }

    [Fact]
    public async Task YearOverYear_AnswersBadPeriodsUnstoredPeriodsAndStrangers()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");
        await Upload(factory, admin, "За период с 01.11.26 по 30.11.26", ("ОРІОН ТОВ", [(Lock, "1.000 .", "50 USD .")]));

        var alone = Json(await admin.GetStringAsync($"{Base}/year-over-year?from=2026-10-01&to=2026-11-01"));
        Assert.False(alone.GetProperty("period").GetProperty("hasLastYear").GetBoolean());
        Assert.Equal(JsonValueKind.Null, alone.GetProperty("turnover").GetProperty("base").ValueKind);
        Assert.Equal(0, alone.GetProperty("rows").GetArrayLength());

        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.GetAsync($"{Base}/year-over-year?from=2026-11-01&to=2026-10-01")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.GetAsync($"{Base}/year-over-year?from=2024-01-01&to=2026-11-01")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.GetAsync($"{Base}/year-over-year?from=2026-11-01&to=2026-11-01&group=other")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.GetAsync($"{Base}/year-over-year?from=2026-11-01&to=2026-11-01&pageSize=30")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await admin.GetAsync($"{Base}/year-over-year?from=2025-01-01&to=2025-12-01")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await factory.CreateClientWithRole("Manager")
            .GetAsync($"{Base}/year-over-year?from=2026-11-01&to=2026-11-01")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient()
            .GetAsync($"{Base}/year-over-year?from=2026-11-01&to=2026-11-01")).StatusCode);
    }

    [Fact]
    public async Task BuyerFlow_FindsNewLostAndRegularBuyers()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");
        await Upload(factory, admin, "За период с 01.08.26 по 31.08.26",
            ("ОРІОН ТОВ", [(Lock, "10.000 .", "100 USD .")]), ("Арка Дім", [(Cylinder, "1.000 .", "40 USD .")]));
        foreach (var period in new[] { "01.09.26 по 30.09.26", "01.10.26 по 31.10.26" })
            await Upload(factory, admin, $"За период с {period}", ("ОРІОН ТОВ", [(Lock, "10.000 .", "100 USD .")]));
        await Upload(factory, admin, "За период с 01.11.26 по 30.11.26",
            ("ОРІОН ТОВ", [(Lock, "10.000 .", "150 USD .")]),
            ("Нова Брама", [(Cylinder, "2.000 .", "30 USD ."), (Lock, "1.000 .", "300 грн .")]));

        var lost = Json(await admin.GetStringAsync($"{Base}/buyer-flow?from=2026-10-01&to=2026-11-30&lostAfter=2&group=lost"));
        Assert.Equal(280m, lost.GetProperty("periodTurnover").GetDecimal());
        var summary = lost.GetProperty("summary");
        Assert.Equal((1, 30m), (summary.GetProperty("new").GetProperty("count").GetInt32(),
            summary.GetProperty("new").GetProperty("turnover").GetDecimal()));
        Assert.Equal((1, 40m), (summary.GetProperty("lost").GetProperty("count").GetInt32(),
            summary.GetProperty("lost").GetProperty("turnover").GetDecimal()));
        Assert.Equal(89.3m, summary.GetProperty("regular").GetProperty("share").GetDecimal());
        var row = Assert.Single(lost.GetProperty("rows").EnumerateArray());
        Assert.Equal(("Арка Дім", "2026-10-01", Cylinder), (row.GetProperty("name").GetString(),
            row.GetProperty("lostMonth").GetString(), row.GetProperty("topProduct").GetString()));
        Assert.Equal([0, 1], lost.GetProperty("months").EnumerateArray().Select(month => month.GetProperty("new").GetInt32()));

        var regular = Json(await admin.GetStringAsync($"{Base}/buyer-flow?from=2026-11-01&to=2026-11-01&group=regular"));
        var orion = Assert.Single(regular.GetProperty("rows").EnumerateArray());
        Assert.Equal(("ОРІОН ТОВ", "000001", 4), (orion.GetProperty("name").GetString(),
            orion.GetProperty("code").GetString(), orion.GetProperty("monthsBought").GetInt32()));
    }

    [Fact]
    public async Task BuyerFlow_AnswersBadInputUnstoredPeriodsAndStrangers()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");
        await Upload(factory, admin, "За период с 01.11.26 по 30.11.26", ("ОРІОН ТОВ", [(Lock, "1.000 .", "50 USD .")]));

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"{Base}/buyer-flow?from=2026-11-01&to=2026-11-01")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.GetAsync($"{Base}/buyer-flow?from=2026-11-01&to=2026-11-01&lostAfter=1")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{Base}/buyer-flow?to=2026-11-01")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await admin.GetAsync($"{Base}/buyer-flow?from=2026-01-01&to=2026-10-31")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await factory.CreateClientWithRole("Manager")
            .GetAsync($"{Base}/buyer-flow?from=2026-11-01&to=2026-11-01")).StatusCode);
    }

    /// <summary>Uploads one month, runs the background task and answers the result of the finished upload.</summary>
    private static async Task Upload(WebApplicationFactory<Program> factory, HttpClient client, string period,
        params (string Buyer, (string Name, string Quantity, string Turnover)[] Products)[] buyers)
    {
        using var response = await client.PostAsync($"{Base}/months", ReportsTestHost.Report(period, buyers));
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Accepted, body);
        var id = Json(body).GetProperty("id").GetString();
        await ReportsTestHost.ProcessUploadsAsync(factory);
        var upload = Json(await client.GetStringAsync($"{Base}/uploads/{id}"));
        Assert.True(upload.GetProperty("status").GetString() == "done", upload.ToString());
    }

    private static JsonElement Json(string body) => JsonDocument.Parse(body).RootElement.Clone();
}
