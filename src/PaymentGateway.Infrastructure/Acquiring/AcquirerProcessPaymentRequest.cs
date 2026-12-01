namespace PaymentGateway.Infrastructure.Acquiring;

public record AcquirerProcessPaymentRequest
(
    string CardNumber,
    string ExpiryDate,
    string Currency,
    int Amount,
    string Cvv
);
