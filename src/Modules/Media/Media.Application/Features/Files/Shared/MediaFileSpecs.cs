namespace Media.Application.Features.Files.Shared;

/// <summary>Pictures of the library only: a PDF belongs to the module that uploaded it.</summary>
internal sealed class MediaFileByIdSpec : SingleResultSpecification<MediaFile>
{
    public MediaFileByIdSpec(MediaFileId id) => Query.Where(file => file.Id == id && file.ContentType != MediaFile.PdfContentType);
}

internal sealed class MediaFilesByIdsSpec : Specification<MediaFile>
{
    public MediaFilesByIdsSpec(IReadOnlyCollection<MediaFileId> ids)
        => Query.Where(file => ids.Contains(file.Id) && file.ContentType != MediaFile.PdfContentType);
}
