using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Infrastructure.Persistence.Payments;

namespace PaymentGateway.Infrastructure.Persistence.Idempotency;

public class IdempotencyRecordRepository(IdempotencyPersistenceMapper mapper) : IIdempotencyRecordRepository
{
    private readonly List<IdempotencyRecord> _records = [];

    public Task<IdempotencyRecordDto> AddAsync(IdempotencyRecordDto idempotencyRecordDto, CancellationToken cancellationToken)
    {
        IdempotencyRecord idempotencyRecord = mapper.ToEntity(idempotencyRecordDto);

        idempotencyRecord.Id = _records.Count + 1; // Simulate auto-incrementing ID
        _records.Add(idempotencyRecord);

        return Task.FromResult(mapper.ToDto(idempotencyRecord));
    }

    public Task<IdempotencyRecordDto?> GetByKeyAsync(Guid key, Guid merchantId, CancellationToken cancellationToken)
    {
        IdempotencyRecord? payment = _records
            .FirstOrDefault(p => p.Key == key && p.MerchantId == merchantId);

        IdempotencyRecordDto? idempotencyRecordDto = payment is not null
            ? mapper.ToDto(payment)
            : null;

        return Task.FromResult(idempotencyRecordDto);
    }
}
