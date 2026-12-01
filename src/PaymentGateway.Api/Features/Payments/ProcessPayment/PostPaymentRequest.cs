namespace PaymentGateway.Api.Features.Payments.ProcessPayment;

public record PostPaymentRequest
(
   Guid IdempotencyKey,
   int CardNumberLastFour,
   int ExpiryMonth,
   int ExpiryYear,
   string Currency,
   int Amount,
   int Cvv
);