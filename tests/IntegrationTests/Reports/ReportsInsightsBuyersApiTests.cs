using System.Net;
using System.Text.Json;
using IntegrationTests.TestSupport.Api;
using Microsoft.AspNetCore.Mvc.Testing;

namespace IntegrationTests.Reports;

/// <summary>Spec reports/002 R-19, R-20, R-21 over HTTP on in-memory stores.</summary>
public sealed class ReportsInsightsBuyersApiTests
{
    private const string Base = "/api/admin/reports/sales";
    private const string Lock = "CLASS Замок висячий KOS 50 (шт.)";
    private const string Cylinder = "KEDR  циліндр ZINK M60 ZN (30*30) (шт.)";
    private const string Rare = "Рідкісна ручка (шт.)";

    [Theory]
    [InlineData("abc?from=2026-11-01&to=2026-11-30")]
    [InlineData("seasonality")]
    [InlineData("buyer-suggestions?buyer=x")]
    public async Task Insights_AreForTheAdministrator(string path)
    {
        using var factory = ReportsTestHost.Create();

        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync($"{Base}/{path}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await factory.CreateClientWithRole("Manager").GetAsync($"{Base}/{path}")).StatusCode);
    }

    [Fact]
    public async Task Abc_ClassesByDollars_ComparesWithLastYear_AndChecksThePeriod()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");
        await Upload(factory, admin,
            ("За период с 01.11.25 по 30.11.25",
                [("ОРІОН ТОВ", [(Lock, "1.000 .", "10 USD .")]), ("Клієнт Два", [(Cylinder, "1.000 .", "90 USD .")])]),
            ("За период с 01.11.26 по 30.11.26",
                [
                    ("ОРІОН ТОВ", [(Lock, "9.000 .", "90 USD ."), (Cylinder, "1.000 .", "5000 грн .")]),
                    ("Клієнт Два", [(Cylinder, "1.000 .", "10 USD .")]),
                ]));

        var products = Json(await admin.GetStringAsync($"{Base}/abc?from=2026-11-20&to=2026-11-20"));
        Assert.Equal(100m, products.GetProperty("turnover").GetDecimal());
        Assert.True(products.GetProperty("hasLastYear").GetBoolean());
        Assert.Equal(JsonValueKind.Null, products.GetProperty("concentration").ValueKind);
        var first = products.GetProperty("items")[0];
        Assert.Equal((Lock, "101", "A", "B"), (first.GetProperty("name").GetString(), first.GetProperty("code").GetString(),
            first.GetProperty("class").GetString(), first.GetProperty("lastYearClass").GetString()));
        Assert.Equal("B", products.GetProperty("items")[1].GetProperty("class").GetString());
        Assert.Equal(2, products.GetProperty("pareto").GetArrayLength());

        var buyers = Json(await admin.GetStringAsync($"{Base}/abc?from=2026-11-01&to=2026-11-01&subject=buyers&class=A"));
        Assert.Equal("ОРІОН ТОВ", Assert.Single(buyers.GetProperty("items").EnumerateArray()).GetProperty("name").GetString());
        Assert.Equal(100m, buyers.GetProperty("concentration").GetProperty("top10Share").GetDecimal());

        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Base}/abc?from=2020-01-01&to=2020-02-01")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{Base}/abc?from=2026-11-01&to=2026-10-01")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{Base}/abc?from=2024-11-01&to=2026-11-01")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.GetAsync($"{Base}/abc?from=2026-11-01&to=2026-11-01&class=D")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{Base}/abc")).StatusCode);
    }

    [Fact]
    public async Task Seasonality_NeedsTwelveWholeMonths_AndFindsThePeakThatComesSoon()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");

        var empty = Json(await admin.GetStringAsync($"{Base}/seasonality"));
        Assert.False(empty.GetProperty("enoughData").GetBoolean());
        Assert.Equal(0, empty.GetProperty("items").GetArrayLength());

        await Upload(factory, admin, Enumerable.Range(1, 12)
            .Select(month =>
            {
                var last = DateTime.DaysInMonth(2025, month);
                var turnover = month is 1 or 2 ? "40 USD ." : "10 USD .";
                return ($"За период с 01.{month:00}.25 по {last}.{month:00}.25",
                    new (string, (string, string, string)[])[]
                    {
                        ("ОРІОН ТОВ", [(Lock, "1.000 .", turnover), (Cylinder, "1.000 .", "10 USD .")]),
                    });
            })
            .ToArray());

        var seasonality = Json(await admin.GetStringAsync($"{Base}/seasonality"));
        Assert.True(seasonality.GetProperty("enoughData").GetBoolean());
        Assert.Equal(12, seasonality.GetProperty("overall").GetArrayLength());
        var row = Assert.Single(seasonality.GetProperty("items").EnumerateArray());
        Assert.Equal((Lock, 1, 2, 12), (row.GetProperty("name").GetString(), row.GetProperty("peakFrom").GetInt32(),
            row.GetProperty("peakTo").GetInt32(), row.GetProperty("buyBefore").GetInt32()));
        Assert.Equal(1, seasonality.GetProperty("soonTotal").GetInt32());

        var all = Json(await admin.GetStringAsync($"{Base}/seasonality?onlySeasonal=false&pageSize=25"));
        Assert.Equal(2, all.GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{Base}/seasonality?pageSize=10")).StatusCode);
    }

    [Fact]
    public async Task BuyerSuggestions_OfferWhatSimilarBuyersTake_AndListWhatStopped()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");
        await Upload(factory, admin, Enumerable.Range(7, 5)
            .Select(month =>
            {
                var last = DateTime.DaysInMonth(2026, month);
                (string, string, string)[] orion = month <= 9
                    ? [(Lock, "1.000 .", "12 USD ."), (Rare, "1.000 .", "30 USD .")]
                    : [(Lock, "1.000 .", "12 USD .")];
                return ($"За период с 01.{month:00}.26 по {last}.{month:00}.26",
                    new (string, (string, string, string)[])[]
                    {
                        ("ОРІОН ТОВ", orion),
                        ("Клієнт Два", [(Lock, "1.000 .", "5 USD ."), (Cylinder, "1.000 .", "10 USD .")]),
                        ("Арка Дім", [(Lock, "1.000 .", "5 USD ."), (Cylinder, "1.000 .", "30 USD .")]),
                    });
            })
            .ToArray());

        var suggestions = Json(await admin.GetStringAsync($"{Base}/buyer-suggestions?buyer={Uri.EscapeDataString("ОРІОН ТОВ")}"));
        Assert.Equal(("ОРІОН ТОВ", "000001", 5), (suggestions.GetProperty("name").GetString(),
            suggestions.GetProperty("code").GetString(), suggestions.GetProperty("months").GetArrayLength()));
        Assert.Equal(2, suggestions.GetProperty("similar").GetInt32());
        var cylinder = Assert.Single(suggestions.GetProperty("suggestions").EnumerateArray());
        Assert.Equal(Cylinder, cylinder.GetProperty("name").GetString());
        Assert.Equal(2, cylinder.GetProperty("takenBy").GetInt32());
        // Five months of 10 and of 30 dollars: 10 and 30 a month, the median is 20.
        Assert.Equal(20m, cylinder.GetProperty("usualPerMonth").GetDecimal());
        var stopped = Assert.Single(suggestions.GetProperty("stopped").EnumerateArray());
        Assert.Equal((Rare, "2026-09-01", 30m), (stopped.GetProperty("name").GetString(),
            stopped.GetProperty("lastMonth").GetString(), stopped.GetProperty("perMonth").GetDecimal()));

        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Base}/buyer-suggestions?buyer=nobody")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{Base}/buyer-suggestions")).StatusCode);
    }

    /// <summary>Uploads one file with a tab per month and runs the background processing.</summary>
    private static async Task Upload(WebApplicationFactory<Program> factory, HttpClient client,
        params (string Period, (string Buyer, (string Name, string Quantity, string Turnover)[] Products)[] Buyers)[] tabs)
    {
        using var response = await client.PostAsync($"{Base}/months", ReportsTestHost.Workbook(tabs));
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Accepted, body);
        var id = Json(body).GetProperty("id").GetString();
        await ReportsTestHost.ProcessUploadsAsync(factory);
        var upload = Json(await client.GetStringAsync($"{Base}/uploads/{id}"));
        Assert.True(upload.GetProperty("status").GetString() == "done", upload.ToString());
    }

    private static JsonElement Json(string body) => JsonDocument.Parse(body).RootElement.Clone();
}
