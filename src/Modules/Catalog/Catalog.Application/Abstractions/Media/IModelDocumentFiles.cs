namespace Catalog.Application.Abstractions.Media;

/// <summary>A stored PDF of a model document.</summary>
public sealed record ModelDocumentFile(long Id, string FileName, string Url, long SizeBytes);

/// <summary>
/// The PDF files of model documents, on the CDN under <c>model-documents/</c>. Infrastructure serves it through the
/// Media contract.
/// </summary>
public interface IModelDocumentFiles
{
    /// <summary>503 without CDN credentials; 400 for bytes that are not a PDF.</summary>
    Task<Result<ModelDocumentFile>> UploadAsync(string fileName, byte[] data, CancellationToken cancellationToken);

    /// <summary>The files that exist among <paramref name="ids"/>, by ID.</summary>
    Task<IReadOnlyDictionary<long, ModelDocumentFile>> GetAsync(IReadOnlyCollection<long> ids,
        CancellationToken cancellationToken);

    Task DeleteAsync(IReadOnlyCollection<long> ids, CancellationToken cancellationToken);
}
