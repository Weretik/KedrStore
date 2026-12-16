using Identity.Application.Features.Roles.Shared;

namespace Identity.Application.Features.Roles.Queries.GetPermissionCatalog;

public sealed record GetPermissionCatalogQuery : IQuery<Result<PermissionCatalogDto>>;
