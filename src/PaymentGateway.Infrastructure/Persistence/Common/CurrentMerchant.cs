using PaymentGateway.Application.Payments.Abstractions;

namespace PaymentGateway.Infrastructure.Persistence.Common;

public class CurrentMerchant : ICurrentMerchant
{
    public Guid GetMerchantId()
    {
        // In a real application, MerchantId would be retrieved from authenticated user's claims.
        return Guid.Parse("11111111-1111-1111-1111-111111111111");
    }
}
