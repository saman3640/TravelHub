using FluentValidation;
using Reservation.Application.Commands;

namespace Reservation.Application.Validators;

public sealed class CreateReservationValidator : AbstractValidator<CreateReservationCommand>
{
    public CreateReservationValidator()
    {
        RuleFor(command => command.TenantId).NotEmpty();
        RuleFor(command => command.Code).NotEmpty().MaximumLength(32);
        RuleFor(command => command.CustomerEmail).NotEmpty().EmailAddress().MaximumLength(256);

        RuleFor(command => command.Items)
            .NotEmpty()
            .WithMessage("A reservation needs at least one item.");

        RuleForEach(command => command.Items).ChildRules(item =>
        {
            item.RuleFor(value => value.Description).NotEmpty().MaximumLength(256);
            item.RuleFor(value => value.Amount).GreaterThan(0m);
            item.RuleFor(value => value.Currency).NotEmpty().Length(3);
            item.RuleFor(value => value.End)
                .GreaterThan(value => value.Start)
                .WithMessage("The end of a date range must be after its start.");
        });
    }
}

public sealed class ConfirmReservationValidator : AbstractValidator<ConfirmReservationCommand>
{
    public ConfirmReservationValidator()
    {
        RuleFor(command => command.ReservationId).NotEmpty();
        RuleFor(command => command.ProviderReference).NotEmpty().MaximumLength(64);
    }
}

public sealed class ReservationReasonValidator : AbstractValidator<CancelReservationCommand>
{
    public ReservationReasonValidator()
    {
        RuleFor(command => command.ReservationId).NotEmpty();
        RuleFor(command => command.Reason).NotEmpty().MaximumLength(512);
    }
}

public sealed class FailReservationValidator : AbstractValidator<FailReservationCommand>
{
    public FailReservationValidator()
    {
        RuleFor(command => command.ReservationId).NotEmpty();
        RuleFor(command => command.Reason).NotEmpty().MaximumLength(512);
    }
}
