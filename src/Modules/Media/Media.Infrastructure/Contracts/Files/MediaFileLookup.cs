using Media.Application.Abstractions.Storage;
using Media.Contracts.Files;

namespace Media.Infrastructure.Contracts.Files;

internal sealed class MediaFileLookup(MediaDbContext db, IMediaUrlBuilder urls) : IMediaFileLookup
{
    public async Task<IReadOnlyDictionary<long, MediaFileReference>> GetFilesAsync(
        IReadOnlyCollection<long> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
            return new Dictionary<long, MediaFileReference>();

        var fileIds = ids.Distinct().Where(id => id > 0).Select(MediaFileId.FromStorage).ToList();
        var files = await db.MediaFiles.AsNoTracking()
            .Where(file => fileIds.Contains(file.Id) && file.ContentType != MediaFile.PdfContentType)
            .Select(file => new { file.Id, file.FileName, file.StorageKey, file.Width, file.Height })
            .ToListAsync(cancellationToken);

        return files.ToDictionary(
            file => file.Id.Value,
            file => new MediaFileReference(
                file.Id.Value, file.StorageKey, file.FileName, urls.Build(file.StorageKey), file.Width, file.Height));
    }
}
