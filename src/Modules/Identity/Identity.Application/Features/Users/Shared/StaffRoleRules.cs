using FluentValidation;
using Identity.Domain.Roles;

namespace Identity.Application.Features.Users.Shared;

/// <summary>
/// The role a staff account gets: a staff role key from «Ролі та доступ» (spec identity/003). Whether the role exists
/// is checked against the stored roles when the account is saved.
/// </summary>
public static class StaffRoleRules
{
    public static IRuleBuilderOptions<T, string> StaffRoleKey<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("Оберіть роль.")
            .MaximumLength(StaffRole.KeyMaxLength).WithMessage("Такої ролі немає.");
}
