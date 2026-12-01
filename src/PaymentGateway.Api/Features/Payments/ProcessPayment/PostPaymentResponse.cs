using PaymentGateway.Domain.Payments.Enums;

namespace PaymentGateway.Api.Features.Payments.ProcessPayment;

public record PostPaymentResponse
(
   Guid Id,
   Guid IdempotencyKey,
   string MerchantReference,
   PaymentStatus Status,
   string CardNumberLastFour,
   int ExpiryMonth,
   int ExpiryYear,
   string Currency,
   int Amount
);