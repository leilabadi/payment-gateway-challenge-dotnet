using PaymentGateway.Domain.Payments.Enums;
using PaymentGateway.Infrastructure.Persistence.Common;

namespace PaymentGateway.Infrastructure.Persistence.Payments;

public class Payment : BaseEntity
{
    public Guid PaymentReference { get; set; }
    public Guid MerchantId { get; set; }
    public required string MerchantReference { get; set; }
    public PaymentStatus Status { get; set; }
    public required string CardNumberLastFour { get; set; }
    public int ExpiryMonth { get; set; }
    public int ExpiryYear { get; set; }
    public required string Currency { get; set; }
    public int Amount { get; set; }
}
