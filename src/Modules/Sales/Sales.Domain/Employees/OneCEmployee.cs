using BuildingBlocks.Domain.Entity;

namespace Sales.Domain.Employees;

/// <summary>A copy of a 1C employee (spec sales/012). Everything in it is 1C's; it is not an admin user.</summary>
public sealed class OneCEmployee : BaseEntity<OneCEmployeeId>, IAggregateRoot
{
    public const int MaxNameLength = 255;
    public const int MaxContactLength = 255;

    public string Name { get; private set; } = null!;
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public DateTimeOffset SyncedAt { get; private set; }

    private OneCEmployee() { }

    public static DomainResult<OneCEmployee> Create(OneCEmployeeId id, string? name, string? email, string? phone,
        DateTimeOffset syncedAt)
    {
        var employee = new OneCEmployee { Id = id };
        var updated = employee.UpdateFromOneC(name, email, phone, syncedAt);
        return updated.IsFailure ? updated.Error! : employee;
    }

    /// <summary>1C sends most contacts empty; an empty contact is stored as none.</summary>
    public DomainResult UpdateFromOneC(string? name, string? email, string? phone, DateTimeOffset syncedAt)
    {
        var (newName, newEmail, newPhone) = (Clean(name), Clean(email), Clean(phone));
        if (newName is null || newName.Length > MaxNameLength)
            return OneCEmployeeErrors.NameInvalid();
        if (newEmail?.Length > MaxContactLength)
            return OneCEmployeeErrors.ContactTooLong("Email");
        if (newPhone?.Length > MaxContactLength)
            return OneCEmployeeErrors.ContactTooLong("Phone");

        (Name, Email, Phone, SyncedAt) = (newName, newEmail, newPhone, syncedAt);
        return DomainResult.Success();
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
