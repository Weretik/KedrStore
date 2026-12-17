using System.Net;
using BuildingBlocks.Application.Outbox;
using BuildingBlocks.Infrastructure.Outbox.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using IntegrationTests.TestSupport.Api;
using Reports.Application.Features.Uploads.Messages;
using Reports.Domain.SalesUploads;
using Reports.Domain.Uploads;
using Reports.Infrastructure.Adapters.Scheduling;
using Reports.Infrastructure.Persistence;
using Scheduling.Application.Features.Catalog;
using Scheduling.Contracts.Tasks;

namespace IntegrationTests.Reports;

/// <summary>Spec reports/001 R-13: the upload queue, its outbox message and a job that was stopped.</summary>
public sealed class SalesUploadQueueTests
{
    private const string Lock = "CLASS Замок висячий KOS 50 (шт.)";

    [Fact]
    public async Task Upload_StoresTheFileAndTheOutboxMessage_InOneSave()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");

        using var response = await admin.PostAsync("/api/admin/reports/sales/months",
            ReportsTestHost.Report("За период с 01.11.26 по 30.11.26", ("ОРІОН ТОВ", [(Lock, "1.000 .", "1 USD .")])));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var db = factory.Services.GetRequiredService<ReportsDbContext>();
        var upload = await db.SalesUploads.AsNoTracking().SingleAsync();
        Assert.Equal(UploadStatus.Queued, upload.Status);
        Assert.NotNull(upload.Content);
        var message = await db.Set<OutboxMessage>().AsNoTracking().SingleAsync();
        Assert.Equal(SalesUploadQueued.TypeName, message.Type);
        Assert.Contains(upload.Id.Value.ToString(), message.Payload, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await db.SalesMonths.ToListAsync());
    }

    [Fact]
    public async Task UploadLeftInProcessing_ByAStoppedJob_IsTakenAgain()
    {
        using var factory = ReportsTestHost.Create();
        using var admin = factory.CreateClientWithRole("Admin");
        await admin.PostAsync("/api/admin/reports/sales/months",
            ReportsTestHost.Report("За период с 01.11.26 по 30.11.26", ("ОРІОН ТОВ", [(Lock, "1.000 .", "1 USD .")])));
        var db = factory.Services.GetRequiredService<ReportsDbContext>();
        var stopped = await db.SalesUploads.SingleAsync();
        stopped.Start(DateTimeOffset.UtcNow);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var summary = await ReportsTestHost.ProcessUploadsAsync(factory);

        Assert.Equal("Оброблено файлів: 1.", summary);
        var done = await db.SalesUploads.AsNoTracking().SingleAsync();
        Assert.Equal(UploadStatus.Done, done.Status);
        Assert.Equal(2, done.Attempts);
        Assert.Null(done.Content);
        Assert.Single(await db.SalesMonths.AsNoTracking().ToListAsync());
        Assert.Equal("Немає файлів у черзі.", await ReportsTestHost.ProcessUploadsAsync(factory));
    }

    [Theory]
    [InlineData(TaskRunRequestOutcome.Requested, OutboxHandlingOutcome.Delivered)]
    [InlineData(TaskRunRequestOutcome.AlreadyRequested, OutboxHandlingOutcome.Delivered)]
    [InlineData(TaskRunRequestOutcome.Running, OutboxHandlingOutcome.RetryAt)]
    [InlineData(TaskRunRequestOutcome.Unknown, OutboxHandlingOutcome.Failed)]
    public async Task QueuedMessage_AsksForTheTask_AndWaitsWhileItRuns(TaskRunRequestOutcome answer,
        OutboxHandlingOutcome expected)
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 16, 18, 0, 0, TimeSpan.Zero));
        var runs = new FakeRuns(answer);

        var handled = await new UploadTaskStarter<SalesUploadQueued>(runs, time)
            .HandleAsync(new SalesUploadQueued(Guid.NewGuid()), Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(expected, handled.Outcome);
        Assert.Equal(ReportUploadsTask.Key, runs.Key);
        if (expected == OutboxHandlingOutcome.RetryAt)
            Assert.Equal(time.GetUtcNow().AddMinutes(1), handled.RetryAtUtc);
    }

    [Fact]
    public void SchedulingCatalogue_HasTheReportsTask()
    {
        var task = ScheduledTaskCatalog.Find(ReportUploadsTask.Key);
        Assert.NotNull(task);
        Assert.False(task.RunsInTick);
    }

    private sealed class FakeRuns(TaskRunRequestOutcome answer) : IScheduledTaskRunRequests
    {
        public string? Key { get; private set; }

        public Task<TaskRunRequestOutcome> RequestAsync(string key, string by, CancellationToken cancellationToken)
        {
            Key = key;
            return Task.FromResult(answer);
        }
    }
}
