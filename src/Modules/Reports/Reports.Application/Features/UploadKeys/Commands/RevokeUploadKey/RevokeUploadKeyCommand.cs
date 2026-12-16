namespace Reports.Application.Features.UploadKeys.Commands.RevokeUploadKey;

/// <summary>R-12: the key stops working at once; a repeat changes nothing.</summary>
public sealed record RevokeUploadKeyCommand : ICommand<Result>;
