using Reports.Application.Features.UploadKeys.Shared;

namespace Reports.Application.Features.UploadKeys.Commands.RevokeUploadKey;

public sealed class RevokeUploadKeyHandler(IReportsRepository<UploadKey> keys, TimeProvider clock)
    : ICommandHandler<RevokeUploadKeyCommand, Result>
{
    public async ValueTask<Result> Handle(RevokeUploadKeyCommand command, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        foreach (var active in await keys.ListAsync(new ActiveUploadKeysSpec(), cancellationToken))
            active.Revoke(now);
        await keys.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
