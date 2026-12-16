namespace Identity.Application.Abstractions.Roles;

/// <summary>What a user's roles give: whether one of them is a staff role, and the union of their permission codes.</summary>
public sealed record StaffAccess(bool IsStaff, IReadOnlySet<string> Codes)
{
    public static StaffAccess None { get; } = new(false, new HashSet<string>(StringComparer.Ordinal));

    public bool Has(string code) => Codes.Contains(code);
}
