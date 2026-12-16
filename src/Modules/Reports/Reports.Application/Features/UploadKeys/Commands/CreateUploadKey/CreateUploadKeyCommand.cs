namespace Reports.Application.Features.UploadKeys.Commands.CreateUploadKey;

/// <summary>R-12: a new key for the upload script; the earlier key stops working.</summary>
public sealed record CreateUploadKeyCommand : ICommand<Result<CreatedUploadKeyDto>>;

/// <param name="Key">The whole key; shown only now, never stored.</param>
public sealed record CreatedUploadKeyDto(string Key, string Prefix, DateTimeOffset CreatedAt);
