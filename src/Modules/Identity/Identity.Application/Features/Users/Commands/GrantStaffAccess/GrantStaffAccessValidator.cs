using FluentValidation;
using Identity.Application.Features.Users.Shared;

namespace Identity.Application.Features.Users.Commands.GrantStaffAccess;

public sealed class GrantStaffAccessValidator : AbstractValidator<GrantStaffAccessCommand>
{
    public GrantStaffAccessValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Role).StaffRoleKey();
        RuleFor(x => x.Password).StaffPassword();
    }
}
