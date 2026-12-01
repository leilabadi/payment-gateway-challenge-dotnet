using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Infrastructure.Persistence.Idempotency;

using Riok.Mapperly.Abstractions;

namespace PaymentGateway.Infrastructure.Persistence.Payments;

[Mapper]
public partial class IdempotencyPersistenceMapper
{
    [MapperIgnoreSource(nameof(IdempotencyRecord.CreatedAt))]
    [MapperIgnoreSource(nameof(IdempotencyRecord.UpdatedAt))]
    public partial IdempotencyRecordDto ToDto(IdempotencyRecord idempotencyRecord);

    [MapperIgnoreTarget(nameof(IdempotencyRecord.CreatedAt))]
    [MapperIgnoreTarget(nameof(IdempotencyRecord.UpdatedAt))]
    public partial IdempotencyRecord ToEntity(IdempotencyRecordDto idempotencyRecordDto);
}
