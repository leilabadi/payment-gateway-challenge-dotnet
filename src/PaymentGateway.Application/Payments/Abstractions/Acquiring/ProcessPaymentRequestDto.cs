namespace PaymentGateway.Application.Payments.Abstractions.Acquiring;

public record ProcessPaymentRequestDto
(
    string CardNumber,
    int ExpiryMonth,
    int ExpiryYear,
    string Currency,
    int Amount,
    int Cvv
);
