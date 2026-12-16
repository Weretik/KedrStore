using FluentValidation;
using Identity.Domain.Roles;

namespace Identity.Application.Features.Roles.Commands.ChangeRole;

public sealed class ChangeRoleValidator : AbstractValidator<ChangeRoleCommand>
{
    public const int MaxPermissions = 200;
    public const int MaxCodeLength = 80;

    public ChangeRoleValidator()
    {
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().WithMessage("Вкажіть назву ролі.")
            .MaximumLength(RoleTitle.MaxLength).WithMessage($"Назва ролі не може бути довшою за {RoleTitle.MaxLength} символів.");
        RuleFor(x => x.Description).MaximumLength(StaffRole.DescriptionMaxLength)
            .WithMessage($"Опис ролі не може бути довшим за {StaffRole.DescriptionMaxLength} символів.");
        RuleFor(x => x.Permissions).NotNull().WithMessage("Передайте список прав.")
            .Must(codes => codes is null || codes.Count <= MaxPermissions).WithMessage("Забагато прав в одному запиті.");
        RuleForEach(x => x.Permissions).NotEmpty().MaximumLength(MaxCodeLength).WithMessage("Невідоме право.");
    }
}
