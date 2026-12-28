namespace Sales.Application.Abstractions.Integrations.OneC;

/// <param name="DeliveryDate">«Дата дост.» of the 1C order; null leaves it empty there.</param>
/// <param name="EmployeeId">The 1C employee the order is made for; null while no employee is configured.</param>
public sealed record OneCOrderDeliveryRequest(
    string CounterpartyId,
    string OrderNumber,
    DateTimeOffset CreatedAtUtc,
    string? Comment,
    IReadOnlyList<OneCOrderDeliveryLineDto> Lines,
    DateOnly? DeliveryDate = null,
    string? EmployeeId = null);

public sealed record OneCOrderDeliveryLineDto(
    string ProductId,
    int Quantity,
    decimal Amount);
