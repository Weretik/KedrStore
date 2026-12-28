namespace Sales.Application.Features.Orders.OneCDelivery.Send;

/// <summary>
/// The 1C employee every order is made for (spec sales/011 R-02), until orders carry the employee of the signed-in user.
/// </summary>
public sealed class OneCOrderEmployeeOptions
{
    public const string SectionName = "Sales:OneCOrderEmployee";

    /// <summary>The employee's ID in 1C, for example «00029»; while it is empty 1C refuses the orders.</summary>
    public string DefaultEmployeeId { get; init; } = string.Empty;

    public string? EmployeeIdOrNull => string.IsNullOrWhiteSpace(DefaultEmployeeId) ? null : DefaultEmployeeId.Trim();
}
