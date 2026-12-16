using BuildingBlocks.Application.Outbox;

namespace Reports.Application.Abstractions.Persistence;

/// <summary>Adds an outbox message to the Reports unit of work; the caller's save stores it with the data (platform/006).</summary>
public interface IReportsOutbox
{
    void Add(IOutboxMessage message);
}
