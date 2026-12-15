using FluentValidation;
using Wallet.Application.Commands;

namespace Wallet.Application.Validators;

public sealed class CreateWalletValidator : AbstractValidator<CreateWalletCommand>
{
    public CreateWalletValidator()
    {
        RuleFor(command => command.OwnerId).NotEmpty();
        RuleFor(command => command.OwnerType).IsInEnum();
        RuleFor(command => command.Currency).NotEmpty().Length(3);
    }
}

public sealed class DepositFundsValidator : AbstractValidator<DepositFundsCommand>
{
    public DepositFundsValidator()
    {
        RuleFor(command => command.WalletId).NotEmpty();
        RuleFor(command => command.Amount).GreaterThan(0m);
        RuleFor(command => command.Currency).NotEmpty().Length(3);
        RuleFor(command => command.Reference).NotEmpty().MaximumLength(128);
    }
}

public sealed class HoldFundsValidator : AbstractValidator<HoldFundsCommand>
{
    public HoldFundsValidator()
    {
        RuleFor(command => command.WalletId).NotEmpty();
        RuleFor(command => command.Amount).GreaterThan(0m);
        RuleFor(command => command.Currency).NotEmpty().Length(3);
        RuleFor(command => command.Reference).NotEmpty().MaximumLength(128);
    }
}

public sealed class ReleaseFundsValidator : AbstractValidator<ReleaseFundsCommand>
{
    public ReleaseFundsValidator()
    {
        RuleFor(command => command.WalletId).NotEmpty();
        RuleFor(command => command.Amount).GreaterThan(0m);
        RuleFor(command => command.Currency).NotEmpty().Length(3);
        RuleFor(command => command.Reference).NotEmpty().MaximumLength(128);
    }
}

public sealed class WithdrawFundsValidator : AbstractValidator<WithdrawFundsCommand>
{
    public WithdrawFundsValidator()
    {
        RuleFor(command => command.WalletId).NotEmpty();
        RuleFor(command => command.Amount).GreaterThan(0m);
        RuleFor(command => command.Currency).NotEmpty().Length(3);
        RuleFor(command => command.Reference).NotEmpty().MaximumLength(128);
    }
}

public sealed class TransferFundsValidator : AbstractValidator<TransferFundsCommand>
{
    public TransferFundsValidator()
    {
        RuleFor(command => command.WalletId).NotEmpty();
        RuleFor(command => command.DestinationWalletId)
            .NotEmpty()
            .NotEqual(command => command.WalletId)
            .WithMessage("A wallet cannot transfer to itself.");
        RuleFor(command => command.Amount).GreaterThan(0m);
        RuleFor(command => command.Currency).NotEmpty().Length(3);
        RuleFor(command => command.Reference).NotEmpty().MaximumLength(128);
    }
}

public sealed class ReverseDepositValidator : AbstractValidator<ReverseDepositCommand>
{
    public ReverseDepositValidator()
    {
        RuleFor(command => command.WalletId).NotEmpty();
        RuleFor(command => command.Reference).NotEmpty().MaximumLength(128);
    }
}

public sealed class CreatePaymentValidator : AbstractValidator<CreatePaymentCommand>
{
    public CreatePaymentValidator()
    {
        RuleFor(command => command.TenantId).NotEmpty();
        RuleFor(command => command.Amount).GreaterThan(0m);
        RuleFor(command => command.Currency).NotEmpty().Length(3);
        RuleFor(command => command.Reference).MaximumLength(128);
        RuleFor(command => command.Provider).IsInEnum();
    }
}
