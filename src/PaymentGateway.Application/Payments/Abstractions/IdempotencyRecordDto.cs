namespace PaymentGateway.Application.Payments.Abstractions;

public record IdempotencyRecordDto
(
    Guid Key,
    Guid MerchantId,
    Guid PaymentReference,
    int? Id = null
);