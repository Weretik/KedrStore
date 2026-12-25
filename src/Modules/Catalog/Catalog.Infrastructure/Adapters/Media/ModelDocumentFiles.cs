using Catalog.Application.Abstractions.Media;
using Media.Contracts.Files;

namespace Catalog.Infrastructure.Adapters.Media;

/// <summary>Serves the PDF files of model documents through the Media contract, never its tables.</summary>
internal sealed class ModelDocumentFiles(IMediaDocumentStore store) : IModelDocumentFiles
{
    public const string StorageDirectory = "model-documents";

    public async Task<Result<ModelDocumentFile>> UploadAsync(string fileName, byte[] data,
        CancellationToken cancellationToken)
    {
        var result = await store.UploadAsync(StorageDirectory, fileName, data, cancellationToken);
        return result switch
        {
            { Status: MediaDocumentUploadStatus.Uploaded, File: { } file } => Result.Success(ToFile(file)),
            { Status: MediaDocumentUploadStatus.StorageUnavailable } =>
                Result<ModelDocumentFile>.Unavailable("Сховище медіа не налаштоване."),
            { Status: MediaDocumentUploadStatus.Invalid, Message: { } message } => Invalid(message),
            _ => Invalid("Файл має бути у форматі PDF."),
        };
    }

    public async Task<IReadOnlyDictionary<long, ModelDocumentFile>> GetAsync(IReadOnlyCollection<long> ids,
        CancellationToken cancellationToken)
        => (await store.GetAsync(StorageDirectory, ids, cancellationToken))
            .ToDictionary(pair => pair.Key, pair => ToFile(pair.Value));

    public Task DeleteAsync(IReadOnlyCollection<long> ids, CancellationToken cancellationToken)
        => store.DeleteAsync(StorageDirectory, ids, cancellationToken);

    private static ModelDocumentFile ToFile(MediaDocumentReference file)
        => new(file.Id, file.FileName, file.Url, file.SizeBytes);

    private static Result<ModelDocumentFile> Invalid(string message)
        => Result<ModelDocumentFile>.Invalid(new ValidationError("file", message, null, ValidationSeverity.Error));
}
