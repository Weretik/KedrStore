using Catalog.Contracts.SiteModels;

namespace Catalog.Application.Features.SiteModelDocuments.Commands.UploadSiteModelDocumentFile;

/// <summary>An uploaded document as the API received it.</summary>
public sealed record DocumentUpload(string FileName, long Length, Func<Stream> OpenReadStream);

/// <summary>
/// Stores a PDF before the document list is saved; the answer's ID goes into the list. A repeat stores a second file
/// that no document names, which is harmless.
/// </summary>
public sealed record UploadSiteModelDocumentFileCommand(DocumentUpload File)
    : ICommand<Result<SiteModelDocumentFileDto>>;
