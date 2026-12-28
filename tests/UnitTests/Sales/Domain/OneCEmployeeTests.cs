using Sales.Domain.Employees;

namespace UnitTests.Sales.Domain;

/// <summary>Spec sales/012 EM-01, EM-02.</summary>
public sealed class OneCEmployeeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AnEmployee_WithoutContacts_IsValid()
    {
        var employee = OneCEmployee.Create(OneCEmployeeId.Create(" АндрПрих ").Value, " АндрПРИХ ", "", " ", Now).Value;

        Assert.Equal(("АндрПрих", "АндрПРИХ", null, null), (employee.Id.Value, employee.Name, employee.Email, employee.Phone));
    }

    [Fact]
    public void AnInvalidUpdate_ChangesNothing()
    {
        var employee = OneCEmployee.Create(OneCEmployeeId.Create("ВалеГ").Value, "ВалеГ", null, "067", Now).Value;

        Assert.True(employee.UpdateFromOneC("Інший", new string('a', OneCEmployee.MaxContactLength + 1), null, Now).IsFailure);
        Assert.True(employee.UpdateFromOneC(" ", null, null, Now).IsFailure);

        Assert.Equal(("ВалеГ", "067"), (employee.Name, employee.Phone));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void ACode_IsRequired(string? value) => Assert.True(OneCEmployeeId.Create(value).IsFailure);
}
