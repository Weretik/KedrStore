using System.Net;
using System.Net.Http.Json;
using IntegrationTests.TestSupport.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sales.Application.Abstractions.Employees;
using Sales.Application.Abstractions.Persistence;
using Sales.Application.Features.Employees.Queries.GetOneCEmployees;
using Sales.Application.Features.OneCSync.Jobs;
using Sales.Infrastructure.Persistence;

namespace IntegrationTests.Sales.Employees;

/// <summary>Spec sales/012: the employee job on the module's own services, and the admin list over HTTP.</summary>
public sealed class OneCEmployeesTests
{
    [Fact]
    public async Task Sync_CopiesTheList_AndRemovesWhoIsGone()
    {
        await using var db = CreateContext();
        using var factory = CreateFactory(db, out var oneC);
        oneC.Employees = [new("АлЛуб", "АлЛуб", "", ""), new("ВалеГ", "ВалеГ", null, null)];
        await RunAsync(factory);

        oneC.Employees = [new("АлЛуб", "Алла", "a@example.com", ""), new("Магазин", "Магазин", "", ""), new("Магазин", "Повтор", "", "")];
        var result = await RunAsync(factory);
        oneC.Employees = [];
        await RunAsync(factory);

        Assert.Equal(new OneCEmployeesSyncResult(1, 1, 1, 1), result);
        Assert.Equal([("АлЛуб", "Алла", "a@example.com"), ("Магазин", "Магазин", null)],
            db.OneCEmployees.AsEnumerable().OrderBy(x => x.Id).Select(x => (x.Id.Value, x.Name, x.Email)));
    }

    [Fact]
    public async Task ARowWithoutACode_StopsTheRemoval()
    {
        await using var db = CreateContext();
        using var factory = CreateFactory(db, out var oneC);
        oneC.Employees = [new("ВалеГ", "ВалеГ", null, null)];
        await RunAsync(factory);

        oneC.Employees = [new("", "Без коду", null, null)];

        Assert.Equal(new OneCEmployeesSyncResult(0, 0, 0, 1), await RunAsync(factory));
        Assert.Single(db.OneCEmployees);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("Manager", HttpStatusCode.Forbidden)]
    [InlineData("Admin", HttpStatusCode.OK)]
    public async Task List_IsForTheSystemSection(string? role, HttpStatusCode expected)
    {
        await using var db = CreateContext();
        using var factory = CreateFactory(db, out var oneC);
        oneC.Employees = [new("ВалеГ", "ВалеГ", null, null), new("АлЛуб", "АлЛуб", null, null)];
        await RunAsync(factory);
        using var client = role is null ? factory.CreateClient() : factory.CreateClientWithRole(role);

        using var response = await client.GetAsync("/api/admin/one-c-employees");

        Assert.Equal(expected, response.StatusCode);
        if (expected != HttpStatusCode.OK) return;
        var list = await response.Content.ReadFromJsonAsync<OneCEmployeeListDto>();
        Assert.NotNull(list!.SyncedAt);
        Assert.Equal(["АлЛуб", "ВалеГ"], list.Items.Select(item => item.Name));
    }

    private static SalesDbContext CreateContext() => new(new DbContextOptionsBuilder<SalesDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static async Task<OneCEmployeesSyncResult> RunAsync(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<SyncOneCEmployeesJob>().RunAsync(CancellationToken.None);
    }

    private static WebApplicationFactory<Program> CreateFactory(SalesDbContext db, out FakeEmployeeSource oneC)
    {
        var source = oneC = new FakeEmployeeSource();
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services =>
            {
                services.AddTestRoleAuthentication();
                services.RemoveAll<IReadSalesDbContext>();
                services.RemoveAll<SalesDbContext>();
                services.AddSingleton(db);
                services.AddSingleton<IReadSalesDbContext>(db);
                services.RemoveAll<IOneCEmployeeSource>();
                services.AddSingleton<IOneCEmployeeSource>(source);
            });
        });
    }

    private sealed class FakeEmployeeSource : IOneCEmployeeSource
    {
        public IReadOnlyList<OneCEmployeeDto> Employees { get; set; } = [];

        public Task<IReadOnlyList<OneCEmployeeDto>> GetEmployeesAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Employees);
    }
}
