using BuildingBlocks.Domain.Abstractions.Errors;

namespace Sales.Domain.Employees;

public static class OneCEmployeeErrors
{
    public static DomainError IdInvalid() =>
        new("sales.one_c_employee.id_invalid", $"Потрібен код співробітника до {OneCEmployeeId.MaxLength} символів.",
            Field: "EmployeeId");

    public static DomainError NameInvalid() =>
        new("sales.one_c_employee.name_invalid", $"Потрібне імʼя співробітника до {OneCEmployee.MaxNameLength} символів.",
            Field: "Name");

    public static DomainError ContactTooLong(string field) =>
        new("sales.one_c_employee.contact_too_long", $"Контакт співробітника — до {OneCEmployee.MaxContactLength} символів.",
            Field: field);
}
