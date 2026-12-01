using FluentValidation;

namespace PaymentGateway.Application.Payments.ProcessPayment;

public sealed class ProcessPaymentCommandValidator : AbstractValidator<ProcessPaymentCommand>
{
    private static readonly string[] SupportedCurrencies = ["GBP", "USD", "EUR"];

    public ProcessPaymentCommandValidator()
    {
        RuleFor(command => command.IdempotencyKey)
            .NotEmpty();

        RuleFor(command => command.CardNumber)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Length(14, 19)
            .Matches("^[0-9]+$");

        RuleFor(command => command.Cvv)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Length(3, 4)
            .Matches("^[0-9]+$");

        RuleFor(command => command.ExpiryMonth)
            .InclusiveBetween(1, 12);

        RuleFor(command => command.ExpiryYear)
            .Must((command, expiryYear) =>
            {
                DateTime currentDate = DateTime.UtcNow;
                return expiryYear > currentDate.Year
                    || expiryYear == currentDate.Year && command.ExpiryMonth >= currentDate.Month;
            })
            .When(command => command.ExpiryMonth is >= 1 and <= 12)
            .WithMessage("Expiry date must be in the future.");

        RuleFor(command => command.Currency)
            .Must(currency => SupportedCurrencies.Contains(currency))
            .WithMessage("Currency must be one of GBP, USD, or EUR.");

        RuleFor(command => command.Amount)
            .GreaterThan(0);
    }
}
