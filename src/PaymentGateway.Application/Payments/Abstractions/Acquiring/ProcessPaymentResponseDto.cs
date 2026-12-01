namespace PaymentGateway.Application.Payments.Abstractions.Acquiring;

public record ProcessPaymentResponseDto
(
    bool? Authorized,
    string? AuthorizationCode
);