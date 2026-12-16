using Reports.Application.Features.UploadKeys.Shared;

namespace Reports.Application.Features.UploadKeys.Commands.CreateUploadKey;

/// <summary>R-12: revokes the active key and stores the hash of a new one, in one save.</summary>
public sealed class CreateUploadKeyHandler(IReportsRepository<UploadKey> keys, TimeProvider clock)
    : ICommandHandler<CreateUploadKeyCommand, Result<CreatedUploadKeyDto>>
{
    public async ValueTask<Result<CreatedUploadKeyDto>> Handle(CreateUploadKeyCommand command,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        foreach (var active in await keys.ListAsync(new ActiveUploadKeysSpec(), cancellationToken))
            active.Revoke(now);

        var secret = UploadKeySecret.New();
        var created = UploadKey.Create(secret, now);
        if (created.IsFailure)
            return created.Error!.ToResult<CreatedUploadKeyDto>();
        await keys.AddAsync(created.Value, cancellationToken);
        await keys.SaveChangesAsync(cancellationToken);
        return Result.Success(new CreatedUploadKeyDto(secret.Key, secret.Prefix, now));
    }
}
