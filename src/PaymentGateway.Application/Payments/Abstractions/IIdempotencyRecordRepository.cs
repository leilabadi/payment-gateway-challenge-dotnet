namespace PaymentGateway.Application.Payments.Abstractions;

public interface IIdempotencyRecordRepository
{
    Task<IdempotencyRecordDto> AddAsync(IdempotencyRecordDto idempotencyRecordDto, CancellationToken cancellationToken);

    Task<IdempotencyRecordDto?> GetByKeyAsync(Guid key, Guid merchantId, CancellationToken cancellationToken);
}
