namespace Reports.Application.Features.UploadKeys.Commands.CheckUploadKey;

/// <summary>R-12: whether a script's key is the active upload key; a match records when it was last used.</summary>
public sealed record CheckUploadKeyCommand(string? Key) : ICommand<Result>;
