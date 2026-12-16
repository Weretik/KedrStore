namespace Identity.Domain.Roles;

/// <summary>Identity of a staff role; the same value as the role's row in <c>AspNetRoles</c>.</summary>
public readonly record struct StaffRoleId
{
    public Guid Value { get; }

    private StaffRoleId(Guid value) => Value = value;

    public static StaffRoleId New() => new(Guid.NewGuid());

    public static StaffRoleId FromStorage(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
