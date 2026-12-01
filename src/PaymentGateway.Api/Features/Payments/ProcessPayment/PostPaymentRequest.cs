namespace PaymentGateway.Api.Features.Payments.ProcessPayment;

public record PostPaymentRequest
(
   Guid IdempotencyKey,
   string CardNumber,
   int ExpiryMonth,
   int ExpiryYear,
   string Currency,
   int Amount,
   string Cvv
);