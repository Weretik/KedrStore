using BuildingBlocks.Application.Outbox;
using BuildingBlocks.Infrastructure.Outbox.Persistence;

namespace Reports.Infrastructure.Persistence;

/// <summary>Adds the message to the Reports context, so the handler's save stores it with the data (platform/006).</summary>
internal sealed class ReportsOutbox(ReportsDbContext dbContext, OutboxWriter writer) : IReportsOutbox
{
    public void Add(IOutboxMessage message) => writer.Add(dbContext, message);
}
