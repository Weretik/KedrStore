using BuildingBlocks.Domain.Results;

namespace Identity.Domain.Roles;

/// <summary>The name of a role on the Admin pages (spec identity/003 R-3): trimmed, 2–60 characters, unique by key.</summary>
public readonly record struct RoleTitle
{
    public const int MinLength = 2;
    public const int MaxLength = 60;

    private RoleTitle(string text) => Text = text;

    public string Text { get; }

    /// <summary>The comparison key: two titles that differ only in case are the same role.</summary>
    public string Key => Text.ToUpperInvariant();

    public static DomainResult<RoleTitle> Create(string? text)
    {
        var trimmed = text?.Trim() ?? string.Empty;
        if (trimmed.Length < MinLength)
            return StaffRoleErrors.TitleTooShort();
        if (trimmed.Length > MaxLength)
            return StaffRoleErrors.TitleTooLong();
        return new RoleTitle(trimmed);
    }

    public static RoleTitle FromStorage(string text) => new(text);

    public override string ToString() => Text;
}
