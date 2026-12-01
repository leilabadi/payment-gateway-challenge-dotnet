using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Infrastructure.Persistence.Payments;

namespace PaymentGateway.Infrastructure.Persistence.Idempotency;

public class IdempotencyRecordRepository(IdempotencyPersistenceMapper mapper) : IIdempotencyRecordRepository
{
    private readonly object _lockObject = new();
    private readonly List<IdempotencyRecord> _records = [];

    public Task<(IdempotencyRecordDto Record, bool IsCreated)> GetOrAddAsync(IdempotencyRecordDto idempotencyRecordDto, CancellationToken cancellationToken)
    {
        lock (_lockObject)
        {
            IdempotencyRecord? existing = _records
                .FirstOrDefault(record => record.Key == idempotencyRecordDto.Key && record.MerchantId == idempotencyRecordDto.MerchantId);

            if (existing is not null)
            {
                return Task.FromResult((mapper.ToDto(existing), false));
            }

            IdempotencyRecord record = mapper.ToEntity(idempotencyRecordDto);
            record.Id = _records.Count + 1;
            _records.Add(record);

            return Task.FromResult((mapper.ToDto(record), true));
        }
    }
}
