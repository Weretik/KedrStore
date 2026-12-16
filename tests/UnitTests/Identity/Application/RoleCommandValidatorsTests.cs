using BuildingBlocks.Application.Validation;
using Identity.Application.Features.Roles.Commands.ChangeRole;
using Identity.Application.Features.Roles.Commands.CreateRole;

namespace UnitTests.Identity.Application;

/// <summary>Spec identity/003: the input of the role commands, in Ukrainian.</summary>
public sealed class RoleCommandValidatorsTests
{
    public RoleCommandValidatorsTests() => UkrainianValidationMessages.Use();

    [Fact]
    public void CreateRole_NeedsATitle()
    {
        var error = Assert.Single(new CreateRoleValidator().Validate(new CreateRoleCommand("", "", null)).Errors);
        Assert.Equal("Вкажіть назву ролі.", error.ErrorMessage);
    }

    [Fact]
    public void CreateRole_RefusesAnEmptyCopySource()
        => Assert.False(new CreateRoleValidator().Validate(new CreateRoleCommand("Склад", "", Guid.Empty)).IsValid);

    [Fact]
    public void ChangeRole_LimitsTheNumberOfCodes()
    {
        var codes = Enumerable.Range(0, ChangeRoleValidator.MaxPermissions + 1).Select(i => $"x{i}").ToList();
        var result = new ChangeRoleValidator().Validate(
            new ChangeRoleCommand(Guid.NewGuid(), "Склад", "", codes, null));

        Assert.Equal("Забагато прав в одному запиті.", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public void ChangeRole_AcceptsAnEmptyList()
        => Assert.True(new ChangeRoleValidator().Validate(
            new ChangeRoleCommand(Guid.NewGuid(), "Склад", "", [], null)).IsValid);
}
