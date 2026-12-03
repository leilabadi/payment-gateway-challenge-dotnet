using System.Text.Json.Serialization;

using PaymentGateway.Domain.Payments.Enums;

namespace PaymentGateway.Api.Features.Payments.ProcessPayment;

public record PostPaymentResponse
(
   Guid Id,
   Guid IdempotencyKey,
   string MerchantReference,
   [property: JsonConverter(typeof(JsonStringEnumConverter))] PaymentStatus Status,
   string CardNumberLastFour,
   int ExpiryMonth,
   int ExpiryYear,
   string Currency,
   int Amount
);