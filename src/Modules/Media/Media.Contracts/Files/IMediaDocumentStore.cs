namespace Media.Contracts.Files;

/// <summary>
/// PDF files other modules offer for download (Catalog: documents of a model). They live on the CDN and in the
/// library's tables, but the picture library never lists or changes them: only the owning module does.
/// </summary>
public interface IMediaDocumentStore
{
    /// <summary>Stores a PDF under <paramref name="storageDirectory"/> with a new unique key.</summary>
    Task<MediaDocumentUploadResult> UploadAsync(string storageDirectory, string fileName, byte[] content,
        CancellationToken cancellationToken);

    /// <summary>The documents of <paramref name="storageDirectory"/> that exist among <paramref name="ids"/>, by ID.</summary>
    Task<IReadOnlyDictionary<long, MediaDocumentReference>> GetAsync(string storageDirectory,
        IReadOnlyCollection<long> ids, CancellationToken cancellationToken);

    /// <summary>Deletes documents of <paramref name="storageDirectory"/> from the CDN and the library; a repeat does nothing.</summary>
    Task DeleteAsync(string storageDirectory, IReadOnlyCollection<long> ids, CancellationToken cancellationToken);
}

/// <summary>A stored PDF as other modules see it.</summary>
public sealed record MediaDocumentReference(long Id, string FileName, string Url, long SizeBytes);

public enum MediaDocumentUploadStatus
{
    Uploaded,

    /// <summary>The CDN credentials are not configured (local runs, tests).</summary>
    StorageUnavailable,

    /// <summary>The bytes are not a PDF.</summary>
    NotAPdf,

    /// <summary>The file name breaks a library rule; <see cref="MediaDocumentUploadResult.Message"/> says which.</summary>
    Invalid,
}

/// <summary><see cref="File"/> is set only when <see cref="Status"/> is <see cref="MediaDocumentUploadStatus.Uploaded"/>.</summary>
public sealed record MediaDocumentUploadResult(
    MediaDocumentUploadStatus Status, MediaDocumentReference? File, string? Message = null);
