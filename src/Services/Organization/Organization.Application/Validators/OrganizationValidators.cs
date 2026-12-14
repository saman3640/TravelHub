using FluentValidation;
using Organization.Application.Commands;

namespace Organization.Application.Validators;

/// <summary>
/// Shape rules only: required, length, format. Business rules stay in the aggregate,
/// so a rule cannot live in two places and disagree with itself.
/// </summary>
public sealed class CreateGsaValidator : AbstractValidator<CreateGsaCommand>
{
    public CreateGsaValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(128);
        RuleFor(command => command.Code).NotEmpty().MaximumLength(32);
    }
}

public sealed class CreateTenantValidator : AbstractValidator<CreateTenantCommand>
{
    public CreateTenantValidator()
    {
        RuleFor(command => command.GsaId).NotEmpty();
        RuleFor(command => command.Code).NotEmpty().MaximumLength(20)
            .Matches("^[A-Za-z0-9][A-Za-z0-9-]{2,19}$")
            .WithMessage("A tenant code must have 3 to 20 characters: A-Z, 0-9 and '-'.");
        RuleFor(command => command.Name).NotEmpty().MaximumLength(128);
        RuleFor(command => command.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(command => command.Phone).NotEmpty().MaximumLength(32);
        RuleFor(command => command.Address).NotEmpty().MaximumLength(256);
    }
}

public sealed class SuspendTenantValidator : AbstractValidator<SuspendTenantCommand>
{
    public SuspendTenantValidator()
    {
        RuleFor(command => command.TenantId).NotEmpty();
        RuleFor(command => command.Reason).NotEmpty().MaximumLength(512);
    }
}

public sealed class AddTenantUserValidator : AbstractValidator<AddTenantUserCommand>
{
    public AddTenantUserValidator()
    {
        RuleFor(command => command.TenantId).NotEmpty();
        RuleFor(command => command.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(command => command.DisplayName).NotEmpty().MaximumLength(128);
    }
}
