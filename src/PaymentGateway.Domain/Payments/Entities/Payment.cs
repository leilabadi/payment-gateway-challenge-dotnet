using PaymentGateway.Domain.Payments.Enums;

namespace PaymentGateway.Domain.Payments.Entities;

public class Payment
{
    public Guid PaymentReference { get; set; }
    public Guid MerchantId { get; set; }
    public Guid MerchantReference { get; set; }
    public PaymentStatus Status { get; set; }
    public required string CardNumberLastFour { get; set; }
    public int ExpiryMonth { get; set; }
    public int ExpiryYear { get; set; }
    public required string Currency { get; set; }
    public int Amount { get; set; }
}
