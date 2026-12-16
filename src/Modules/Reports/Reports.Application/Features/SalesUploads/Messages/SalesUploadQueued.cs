using BuildingBlocks.Application.Outbox;

namespace Reports.Application.Features.SalesUploads.Messages;

/// <summary>R-13: a sales upload waits; its delivery asks «Фонові задачі» to run <see cref="SalesUploadsTask"/>.</summary>
public sealed record SalesUploadQueued(Guid UploadId) : IOutboxMessage
{
    public const string TypeName = "reports.sales-upload-queued";
}
