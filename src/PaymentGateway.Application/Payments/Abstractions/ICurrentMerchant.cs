namespace PaymentGateway.Application.Payments.Abstractions;

public interface ICurrentMerchant
{
    Guid GetMerchantId();
}
