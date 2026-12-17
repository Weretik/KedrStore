namespace Reports.Application.Features.Uploads.Files;

/// <summary>An uploaded report file as the API received it (sales or movement).</summary>
public sealed record ReportFileUpload(string FileName, long Length, Func<Stream> OpenReadStream)
{
    public const string NotExcelMessage = "Файл має бути Excel (.xlsx). Збережіть таблицю як .xlsx і спробуйте ще раз.";
    private static readonly byte[] ZipSignature = [0x50, 0x4B, 0x03, 0x04];

    /// <summary>The file's bytes, or 400 when it is not an .xlsx (a zip); the content is read in the background task.</summary>
    public async Task<Result<byte[]>> ReadExcelAsync(CancellationToken cancellationToken)
    {
        byte[] content;
        await using (var stream = OpenReadStream())
        using (var copy = new MemoryStream())
        {
            await stream.CopyToAsync(copy, cancellationToken);
            content = copy.ToArray();
        }

        return content.AsSpan().StartsWith(ZipSignature)
            ? Result.Success(content)
            : Result<byte[]>.Invalid(new ValidationError(UploadErrors.FileField, NotExcelMessage, null,
                ValidationSeverity.Error));
    }
}
