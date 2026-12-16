using Reports.Application.Features.UploadKeys.Shared;

namespace Reports.Application.Features.UploadKeys.Commands.CheckUploadKey;

/// <summary>R-12: looks the key up by its hash; an unknown, revoked or missing key is Unauthorized.</summary>
public sealed class CheckUploadKeyHandler(IReportsRepository<UploadKey> keys, TimeProvider clock)
    : ICommandHandler<CheckUploadKeyCommand, Result>
{
    public async ValueTask<Result> Handle(CheckUploadKeyCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Key) || !command.Key.Trim().StartsWith(UploadKeySecret.Start,
                StringComparison.Ordinal))
            return Result.Unauthorized();

        var key = await keys.FirstOrDefaultAsync(new UploadKeyByHashSpec(UploadKeySecret.HashOf(command.Key)),
            cancellationToken);
        if (key is null)
            return Result.Unauthorized();

        key.MarkUsed(clock.GetUtcNow());
        await keys.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
