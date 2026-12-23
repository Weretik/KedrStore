using Catalog.Application.Features.SiteModels.Shared;
using Media.Contracts.Files;

namespace Catalog.Infrastructure.Adapters.Media;

/// <summary>Receives library replace and delete events and updates the model descriptions that show the file.</summary>
internal sealed class SiteModelMediaFileChangeListener(SiteModelDescriptionPictures pictures) : IMediaFileChangeListener
{
    public Task OnFileReplacedAsync(long fileId, string url, CancellationToken cancellationToken)
        => pictures.RefreshAsync(fileId, cancellationToken);

    public Task OnFileDeletedAsync(long fileId, CancellationToken cancellationToken)
        => pictures.RefreshAsync(fileId, cancellationToken);
}
