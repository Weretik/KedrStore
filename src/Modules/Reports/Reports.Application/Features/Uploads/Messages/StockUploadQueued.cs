using BuildingBlocks.Application.Outbox;

namespace Reports.Application.Features.Uploads.Messages;

/// <summary>Reports/003 S-2: a movement upload waits; its delivery asks «Фонові задачі» to run <see cref="ReportUploadsTask"/>.</summary>
public sealed record StockUploadQueued(Guid UploadId) : IOutboxMessage
{
    public const string TypeName = "reports.stock-upload-queued";
}
