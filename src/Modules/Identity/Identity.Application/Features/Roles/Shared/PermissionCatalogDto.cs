namespace Identity.Application.Features.Roles.Shared;

/// <summary>The permission grid of the role page: menu groups, their sections and actions, then the special actions.</summary>
public sealed record PermissionCatalogDto(IReadOnlyList<PermissionGroupDto> Groups, IReadOnlyList<SpecialPermissionDto> Specials);

public sealed record PermissionGroupDto(string Title, IReadOnlyList<PermissionSectionDto> Sections);

/// <summary>A section; <see cref="Actions"/> are <c>view</c>, <c>edit</c>, <c>delete</c> as far as the section has them.</summary>
public sealed record PermissionSectionDto(string Code, string Title, IReadOnlyList<string> Actions);

public sealed record SpecialPermissionDto(string Code, string Title);
