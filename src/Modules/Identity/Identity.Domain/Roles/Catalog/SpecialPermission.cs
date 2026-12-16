namespace Identity.Domain.Roles.Catalog;

/// <summary>An action outside the section grid, such as the mobile app or the site structure (spec identity/003 R-1).</summary>
public sealed record SpecialPermission(string Code, string Title);
