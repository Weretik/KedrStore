using Catalog.Application.Abstractions.Media;
using Catalog.Contracts.SiteModels;

namespace Catalog.Application.Features.SiteModelDocuments.Commands.UploadSiteModelDocumentFile;

/// <summary>Stores the PDF on the CDN under <c>model-documents/</c>; the content is checked, not the file name.</summary>
public sealed class UploadSiteModelDocumentFileHandler(IModelDocumentFiles files)
    : ICommandHandler<UploadSiteModelDocumentFileCommand, Result<SiteModelDocumentFileDto>>
{
    public async ValueTask<Result<SiteModelDocumentFileDto>> Handle(UploadSiteModelDocumentFileCommand command,
        CancellationToken cancellationToken)
    {
        // The validator has checked the length the server measured for the multipart part.
        var data = new byte[command.File.Length];
        await using (var content = command.File.OpenReadStream())
            await content.ReadExactlyAsync(data, cancellationToken);

        var name = Path.GetFileName(command.File.FileName);
        var stored = await files.UploadAsync(string.IsNullOrWhiteSpace(name) ? "document.pdf" : name, data,
            cancellationToken);
        return stored.Map(file => new SiteModelDocumentFileDto(file.Id, file.FileName, file.SizeBytes, file.Url));
    }
}
