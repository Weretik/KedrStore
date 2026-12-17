using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IntegrationTests.TestSupport.Api;
using Microsoft.AspNetCore.Mvc.Testing;

namespace IntegrationTests.Reports;

/// <summary>
/// Spec reports/003: the movement upload through the queue and the task (S-1…S-5), code matching (S-6, S-8…S-10), the
/// analysis reads (S-12, S-20, S-21) and access (S-23), on the in-memory host.
/// </summary>
public sealed class StockApiTests
{
    private const string Stock = "/api/admin/reports/stock";
    private const string Sales = "/api/admin/reports/sales";
    private const string Lock = "CLASS Замок висячий KOS 50 (шт.)";

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("Manager", HttpStatusCode.Forbidden)]
    [InlineData("Admin", HttpStatusCode.OK)]
    public async Task Stock_IsForTheAdministrator(string? role, HttpStatusCode expected)
    {
        using var factory = ReportsTestHost.Create();
        using var client = role is null ? factory.CreateClient() : factory.CreateClientWithRole(role);

        foreach (var path in new[] { "months", "uploads", "groups", "code-links", "codes-without-product" })
            Assert.Equal(expected, (await client.GetAsync($"{Stock}/{path}")).StatusCode);
        if (expected != HttpStatusCode.OK)
        {
            Assert.Equal(expected, (await client.GetAsync($"{Stock}/summary")).StatusCode);
            Assert.Equal(expected, (await client.PutAsJsonAsync($"{Stock}/code-links", new { name = "x" })).StatusCode);
        }
    }

    [Fact]
    public async Task Movement_IsStoredThroughTheQueue_AndTheAnalysisReadsIt()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Stock}/summary")).StatusCode);

        await Queue(admin, $"{Sales}/months", ReportsTestHost.Report("За период с 01.11.26 по 30.11.26",
            ("ОРІОН ТОВ", [(Lock, "2.000 .", "20 USD ."), ("Ручка R01 (шт.)", "1.000 .", "5 USD .")])));
        var id = await Queue(admin, $"{Stock}/uploads", ReportsTestHost.Movement(("01.11.26 - 30.11.26", "Замки",
        [
            (Lock, "101", 10, 0, 2, 8),
            ("Ручка KEDR R01 SN (шт.)", "999", 5, 0, 0, 5),
            ("Мінус (шт.)", "998", 0, 0, 1, -1),
        ])));
        await ReportsTestHost.ProcessUploadsAsync(factory);

        var upload = Json(await admin.GetStringAsync($"{Stock}/uploads/{id}"));
        Assert.Equal("done", upload.GetProperty("status").GetString());
        var result = upload.GetProperty("result");
        Assert.Equal((3, 3, 1), (result.GetProperty("rows").GetInt32(), result.GetProperty("newCodes").GetInt32(),
            result.GetProperty("negativeRows").GetInt32()));
        Assert.Single(Json(await admin.GetStringAsync($"{Stock}/uploads")).EnumerateArray());

        var month = Json(await admin.GetStringAsync($"{Stock}/months"))[0];
        Assert.Equal("2026-11-01", month.GetProperty("month").GetString());
        Assert.False(month.GetProperty("isPartial").GetBoolean());
        Assert.Equal(1, month.GetProperty("negativeRows").GetInt32());
        Assert.Equal(12m, month.GetProperty("end").GetDecimal());

        var product = Json(await admin.GetStringAsync($"{Stock}/products/101?month=2026-11"));
        Assert.Equal((8m, 10m), (product.GetProperty("stock").GetDecimal(), product.GetProperty("price").GetDecimal()));
        Assert.Equal(24, product.GetProperty("months").GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Stock}/products/5555")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{Stock}/slow?month=листопад")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Stock}/slow?month=2026-10")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"{Stock}/slow")).StatusCode);
        var summary = Json(await admin.GetStringAsync($"{Stock}/summary"));
        Assert.Equal(80m, summary.GetProperty("tiles").GetProperty("stock").GetProperty("dollars").GetDecimal());
        Assert.Equal("Замки", Json(await admin.GetStringAsync($"{Stock}/groups"))[0].GetProperty("group").GetString());
    }

    [Fact]
    public async Task Names_AreLinkedByHand_AndCodesWithoutProductCanBeHidden()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");
        await Queue(admin, $"{Sales}/months", ReportsTestHost.Report("За период с 01.11.26 по 30.11.26",
            ("ОРІОН ТОВ", [(Lock, "2.000 .", "20 USD ."), ("Ручка R01 SN акція (шт.)", "1.000 .", "5 USD .")])));
        await Queue(admin, $"{Stock}/uploads", ReportsTestHost.Movement(("01.11.26 - 30.11.26", "Ручки",
            [(Lock, "101", 10, 0, 2, 8), ("Ручка R01 SN (шт.)", "999", 5, 0, 0, 5)])));
        await ReportsTestHost.ProcessUploadsAsync(factory);

        var links = Json(await admin.GetStringAsync($"{Stock}/code-links"));
        var name = Assert.Single(links.GetProperty("rows").EnumerateArray());
        var suggestion = name.GetProperty("suggestions")[0];
        Assert.Equal(("999", "same"), (suggestion.GetProperty("code").GetString(), suggestion.GetProperty("verdict").GetString()));
        Assert.Equal(1, links.GetProperty("summary").GetProperty("resolved").GetInt32());

        var text = name.GetProperty("name").GetString();
        Assert.Equal(HttpStatusCode.NotFound,
            (await admin.PutAsJsonAsync($"{Stock}/code-links", new { name = text, code = "5555" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await admin.PutAsJsonAsync($"{Stock}/code-links", new { name = "Немає такої", code = "999" })).StatusCode);
        using var linked = await admin.PutAsJsonAsync($"{Stock}/code-links", new { name = text, code = "999" });
        Assert.Equal(HttpStatusCode.OK, linked.StatusCode);
        Assert.Equal(0, Json(await admin.GetStringAsync($"{Stock}/code-links")).GetProperty("total").GetInt32());
        await admin.PutAsJsonAsync($"{Stock}/code-links", new { name = text });
        Assert.Equal(1, Json(await admin.GetStringAsync($"{Stock}/code-links")).GetProperty("total").GetInt32());

        var codes = Json(await admin.GetStringAsync($"{Stock}/codes-without-product"));
        Assert.Equal("999", Assert.Single(codes.GetProperty("rows").EnumerateArray()).GetProperty("code").GetString());
        using var hidden = await admin.PutAsJsonAsync($"{Stock}/codes-without-product/999", new { hidden = true });
        Assert.Equal(HttpStatusCode.OK, hidden.StatusCode);
        var after = Json(await admin.GetStringAsync($"{Stock}/codes-without-product"));
        Assert.Equal((0, 1), (after.GetProperty("total").GetInt32(), after.GetProperty("hidden").GetInt32()));
    }

    [Fact]
    public async Task OneYearOfMovement_AnswersEveryStockRead()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");
        var months = Enumerable.Range(1, 12).ToArray();
        foreach (var m in months)
            await Queue(admin, $"{Sales}/months", ReportsTestHost.Report($"За период с 01.{m:00}.25 по {DateTime.DaysInMonth(2025, m)}.{m:00}.25",
                ("ОРІОН ТОВ", [(Lock, m % 3 == 0 ? "." : "6.000 .", "60 USD ."), ("Ручка R01 (шт.)", "1.000 .", "5 USD .")])));
        await Queue(admin, $"{Stock}/uploads", ReportsTestHost.Movement(months.Select(m =>
            ($"01.{m:00}.25 - {DateTime.DaysInMonth(2025, m)}.{m:00}.25", "Замки",
            new (string, string, decimal, decimal, decimal, decimal)[]
            {
                (Lock, "101", m == 1 ? 0 : 1, m == 4 ? 200 : 6, m % 3 == 0 ? 0 : 6, m == 4 ? 195 : (m % 5 == 0 ? 0 : 1)),
                ("Ручка KEDR R01 SN (шт.) (шт.)", "999", 0.5m, -2, -1, -0.5m),
                ("Під замовлення (шт.)", "997", 0, 3, 3, 0),
                ("Без продажів (шт.)", "996", 4, 0, 0, 4),
            })).ToArray()));
        await ReportsTestHost.ProcessUploadsAsync(factory);

        string[] urls =
        [
            "summary", "slow", "slow?mode=overYear", "slow?minMonths=12", "purchases", "purchases?kind=under",
            "purchases?kind=toOrder", "forecast", "turnover", "discrepancies", "abc", "products/101", "groups",
            "code-links", "codes-without-product", "months",
        ];
        foreach (var url in urls)
        {
            var separator = url.Contains('?') ? '&' : '?';
            var response = await admin.GetAsync(url is "groups" or "code-links" or "codes-without-product" or "months"
                ? $"{Stock}/{url}" : $"{Stock}/{url}{separator}month=2025-12");
            Assert.True(response.IsSuccessStatusCode, $"{url}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        }
    }

    private static async Task<string> Queue(HttpClient client, string url, HttpContent file)
    {
        using var response = await client.PostAsync(url, file);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Accepted, body);
        return Json(body).GetProperty("id").GetString()!;
    }

    private static JsonElement Json(string body) => JsonDocument.Parse(body).RootElement.Clone();
}
