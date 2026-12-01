using PaymentGateway.Domain.Payments.Enums;

namespace PaymentGateway.Application.Payments.Abstractions;

public record PaymentDto
(
    Guid PaymentReference,
    Guid MerchantId,
    string MerchantReference,
    PaymentStatus Status,
    string CardNumberLastFour,
    int ExpiryMonth,
    int ExpiryYear,
    string Currency,
    int Amount,
    int? Id = null
);