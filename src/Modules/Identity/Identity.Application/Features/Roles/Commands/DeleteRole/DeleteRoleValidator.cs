using FluentValidation;

namespace Identity.Application.Features.Roles.Commands.DeleteRole;

public sealed class DeleteRoleValidator : AbstractValidator<DeleteRoleCommand>
{
    public DeleteRoleValidator()
    {
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.ReplacementRoleId).NotEqual(Guid.Empty).WithMessage("Оберіть роль для користувачів.");
    }
}
