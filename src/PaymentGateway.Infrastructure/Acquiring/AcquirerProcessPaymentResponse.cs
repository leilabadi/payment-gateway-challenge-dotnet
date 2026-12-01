namespace PaymentGateway.Infrastructure.Acquiring;

public record AcquirerProcessPaymentResponse
(
    bool Authorized,
    string AuthorizationCode
);
