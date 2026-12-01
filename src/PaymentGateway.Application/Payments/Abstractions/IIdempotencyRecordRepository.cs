namespace PaymentGateway.Application.Payments.Abstractions;

public interface IIdempotencyRecordRepository
{
    Task<(IdempotencyRecordDto Record, bool IsCreated)> GetOrAddAsync(IdempotencyRecordDto idempotencyRecordDto, CancellationToken cancellationToken);
}
