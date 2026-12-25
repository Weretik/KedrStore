using Media.Application.Abstractions.Storage;
using Media.Contracts.Files;

namespace Media.Infrastructure.Contracts.Files;

/// <summary>
/// Serves <see cref="IMediaDocumentStore"/>: CDN first, then the row; a failed save removes the new CDN file. A
/// document has no library folder, and its content type keeps it out of the picture library.
/// </summary>
internal sealed class MediaDocumentStore(
    MediaDbContext db, IMediaStorage storage, IMediaUrlBuilder urls, TimeProvider clock) : IMediaDocumentStore
{
    public async Task<MediaDocumentUploadResult> UploadAsync(string storageDirectory, string fileName, byte[] content,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (!storage.IsConfigured)
            return new MediaDocumentUploadResult(MediaDocumentUploadStatus.StorageUnavailable, null);
        if (!content.AsSpan().StartsWith("%PDF-"u8))
            return new MediaDocumentUploadResult(MediaDocumentUploadStatus.NotAPdf, null);

        var key = $"{Prefix(storageDirectory)}{Guid.NewGuid():N}.pdf";
        var created = MediaFile.Create(null, fileName,
            new MediaFileContent(key, MediaFile.PdfContentType, content.Length, null, null), clock.GetUtcNow());
        if (created.IsFailure)
            return new MediaDocumentUploadResult(MediaDocumentUploadStatus.Invalid, null, created.Error!.Message);

        var file = created.Value;
        using var stream = new MemoryStream(content, writable: false);
        await storage.UploadAsync(key, stream, cancellationToken);
        try
        {
            db.MediaFiles.Add(file);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(key, CancellationToken.None);
            throw;
        }

        return new MediaDocumentUploadResult(MediaDocumentUploadStatus.Uploaded,
            new MediaDocumentReference(file.Id.Value, file.FileName, urls.Build(key), file.SizeBytes));
    }

    public async Task<IReadOnlyDictionary<long, MediaDocumentReference>> GetAsync(string storageDirectory,
        IReadOnlyCollection<long> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
            return new Dictionary<long, MediaDocumentReference>();

        var files = await Documents(storageDirectory, ids).AsNoTracking()
            .Select(file => new { file.Id, file.FileName, file.StorageKey, file.SizeBytes })
            .ToListAsync(cancellationToken);
        return files.ToDictionary(file => file.Id.Value, file =>
            new MediaDocumentReference(file.Id.Value, file.FileName, urls.Build(file.StorageKey), file.SizeBytes));
    }

    public async Task DeleteAsync(string storageDirectory, IReadOnlyCollection<long> ids,
        CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
            return;

        // The CDN file goes first, as in the library's own delete: a failure leaves the row that names it.
        var files = await Documents(storageDirectory, ids).ToListAsync(cancellationToken);
        foreach (var file in files)
            await storage.DeleteAsync(file.StorageKey, cancellationToken);
        db.MediaFiles.RemoveRange(files);
        await db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<MediaFile> Documents(string storageDirectory, IReadOnlyCollection<long> ids)
    {
        var fileIds = ids.Where(id => id > 0).Distinct().Select(MediaFileId.Create).ToArray();
        var prefix = Prefix(storageDirectory);
        return db.MediaFiles.Where(file => fileIds.Contains(file.Id) && file.ContentType == MediaFile.PdfContentType
                                                                  && file.StorageKey.StartsWith(prefix));
    }

    private static string Prefix(string storageDirectory) => storageDirectory.Trim().Trim('/') + "/";
}
