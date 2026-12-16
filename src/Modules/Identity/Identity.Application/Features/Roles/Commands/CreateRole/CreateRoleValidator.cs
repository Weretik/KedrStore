using FluentValidation;
using Identity.Domain.Roles;

namespace Identity.Application.Features.Roles.Commands.CreateRole;

public sealed class CreateRoleValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("Вкажіть назву ролі.")
            .MaximumLength(RoleTitle.MaxLength).WithMessage($"Назва ролі не може бути довшою за {RoleTitle.MaxLength} символів.");
        RuleFor(x => x.Description).MaximumLength(StaffRole.DescriptionMaxLength)
            .WithMessage($"Опис ролі не може бути довшим за {StaffRole.DescriptionMaxLength} символів.");
        RuleFor(x => x.CopyFromRoleId).NotEqual(Guid.Empty).WithMessage("Оберіть роль, з якої скопіювати права.");
    }
}
