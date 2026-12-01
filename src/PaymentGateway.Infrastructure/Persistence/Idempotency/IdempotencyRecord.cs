using PaymentGateway.Infrastructure.Persistence.Common;

namespace PaymentGateway.Infrastructure.Persistence.Idempotency;

public class IdempotencyRecord : BaseEntity
{
    public Guid Key { get; set; }
    public Guid MerchantId { get; set; }
    public Guid PaymentReference { get; set; }
}
