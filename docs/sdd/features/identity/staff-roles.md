# Staff roles and permissions

**Static code check:** 2026-12-25. **Module:** Identity. **Consumer:** React Admin «Система → Ролі та доступ», the admin menu and every staff endpoint. **Spec:** [identity/003](../../specs/identity/003-role-permissions/README.md), [identity/004](../../specs/identity/004-seo-administrator/README.md), [ADR-0020](../../architecture/decisions/0020-permissions-per-section-from-the-database.md).

An administrator creates, renames and deletes staff roles and ticks for each admin section «Перегляд», «Редагування», «Видалення», plus special actions (the mobile app, the site structure, the retail price file). Edit brings view, delete brings edit and view. «Адміністратор» and «SEO-адмін» are locked: the first has every permission except the SEO changes, the second has all, and no other role can be given an SEO change (`PermissionCatalog.SeoCodes`). Deleting a role that people have moves them to a replacement role. Every staff endpoint checks the caller's permissions; `GET /api/auth/session/me` lists them so the admin hides what the user cannot open, with the title of the user's role (`roleTitle`, also in `GET /api/profile`).

## Structure and relationships

[RolesEndpoints](../../../../src/Modules/Identity/Identity.Api/Endpoints/Roles/RolesEndpoints.cs) at `/api/admin/roles` (tag `AdminRoles`, permission `system.roles`) list roles, give the permission catalog, create (optionally copying another role's rights), change (with the `xmin` version) and delete (`?replacementRoleId=`). The aggregate [StaffRole](../../../../src/Modules/Identity/Identity.Domain/Roles/StaffRole.cs) keeps the closed code set and refuses changes to the locked role; [PermissionCatalog](../../../../src/Modules/Identity/Identity.Domain/Roles/Catalog/PermissionCatalog.cs) is the fixed list of sections and special actions, mirrored for other modules by [PermissionCodes](../../../../src/Modules/Identity/Identity.Contracts/Authorization/PermissionCodes.cs). [StaffRoleRepository](../../../../src/Modules/Identity/Identity.Infrastructure/Persistence/Roles/StaffRoleRepository.cs) keeps the paired `AspNetRoles` row (its name is the role claim) and moves users with new security stamps.

Endpoint groups of every module call `RequirePermission(section, readers…)` or `RequireAnyPermission(code…)` from [BuildingBlocks.Api](../../../../src/BuildingBlocks/BuildingBlocks.Api/Authorization/PermissionEndpointExtensions.cs). [PermissionAuthorizationHandler](../../../../src/Modules/Identity/Identity.Api/Authorization/PermissionAuthorizationHandler.cs) reads the role claims, asks [CachedRolePermissionsReader](../../../../src/Modules/Identity/Identity.Infrastructure/Roles/CachedRolePermissionsReader.cs) (60 s per instance) and applies [PermissionCheck](../../../../src/Modules/Identity/Identity.Api/Authorization/PermissionCheck.cs): the HTTP method gives the action, a reader section's view opens reads. [RoleSeeder](../../../../src/Modules/Identity/Identity.Infrastructure/Seeding/RoleSeeder.cs) creates Admin, SeoAdmin, Seo and Manager once ([StaffRoleDefaults](../../../../src/Modules/Identity/Identity.Domain/Roles/StaffRoleDefaults.cs)).

## Code structure

```text
src/BuildingBlocks/BuildingBlocks.Api/Authorization/  # RequirePermission, RequireAnyPermission, WithPermissionAction, HasAnyPermissionAsync
src/Modules/Identity/
├── Identity.Domain/Roles/  # StaffRole (root), StaffRoleId, RoleTitle, Permission, StaffRoleErrors, StaffRoleDefaults
│   └── Catalog/  # PermissionCatalog, PermissionSection, PermissionAction, SpecialPermission
├── Identity.Contracts/Authorization/  # PermissionCodes, PolicyNames (RequireAdminRole, Staff), RoleNames
├── Identity.Application/
│   ├── Abstractions/Roles/  # IStaffRoleRepository, IStaffRoleQueries, IRolePermissionsReader, StaffAccess, RoleSaveOutcome
│   └── Features/Roles/  # Queries GetRoles, GetPermissionCatalog; Commands CreateRole, ChangeRole, DeleteRole; Shared DTOs
├── Identity.Infrastructure/
│   ├── Persistence/Roles/  # StaffRoleConfiguration, StaffRoleColumns, StaffRoleRepository
│   ├── Roles/  # CachedRolePermissionsReader, StaffRoleQueries, StaffRoleDirectory (role keys and titles for Users)
│   └── Seeding/RoleSeeder.cs  # built-in roles and their default rights, once
└── Identity.Api/
    ├── Authorization/  # PermissionAuthorizationHandler, PermissionCheck
    └── Endpoints/Roles/  # one folder per use case, Shared responses
```

## Structure diagram

```mermaid
flowchart LR
    A["Admin «Ролі та доступ»"] --> E["/api/admin/roles (system.roles)"]
    E --> H["Features/Roles handlers"]
    H --> R["StaffRoleRepository: StaffRoles + AspNetRoles + users"]
    H --> C["CachedRolePermissionsReader (drop on save)"]
    X["Any staff endpoint group: RequirePermission"] --> P["PermissionAuthorizationHandler"]
    P --> C
```

## Tests

Unit: [StaffRoleTests](../../../../tests/UnitTests/Identity/Domain/StaffRoleTests.cs), [RoleTitleTests](../../../../tests/UnitTests/Identity/Domain/RoleTitleTests.cs), [PermissionCatalogTests](../../../../tests/UnitTests/Identity/Domain/PermissionCatalogTests.cs) (codes match the contracts, defaults), [PermissionCheckTests](../../../../tests/UnitTests/Identity/Api/PermissionCheckTests.cs), [PermissionActionTests](../../../../tests/UnitTests/Identity/Api/PermissionActionTests.cs), [RoleCommandValidatorsTests](../../../../tests/UnitTests/Identity/Application/RoleCommandValidatorsTests.cs) — `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Identity"`.

Integration (PostgreSQL): [RolesApiTests](../../../../tests/IntegrationTests/Identity/Roles/RolesApiTests.cs), [RoleDeletionApiTests](../../../../tests/IntegrationTests/Identity/Roles/RoleDeletionApiTests.cs) — `--filter "FullyQualifiedName~IntegrationTests.Identity.Roles"`. In-memory API tests sign in with built-in roles holding their default rights ([DefaultRolePermissionsReader](../../../../tests/IntegrationTests/TestSupport/Api/DefaultRolePermissionsReader.cs)).

Architecture: [PermissionCoverageTests](../../../../tests/ArchitectureTests/Hosts/PermissionCoverageTests.cs) — every staff group names a permission; no module checks Seo or Manager by name.

## Related sources

[Contract](../../contracts/openapi.json) · [Authorization](../../architecture/security/authorization/roles-and-policies.md) · [Staff accounts](staff-accounts.md).
