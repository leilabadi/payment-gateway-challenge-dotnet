using PaymentGateway.Domain.Payments.Enums;

namespace PaymentGateway.Domain.Payments.Entities;

public sealed class Payment
{
    private static readonly HashSet<string> SupportedCurrencies = ["GBP", "USD", "EUR"];

    public Guid PaymentReference { get; }
    public Guid MerchantId { get; }
    public string MerchantReference { get; }
    public PaymentStatus Status { get; }
    public string CardNumberLastFour { get; }
    public int ExpiryMonth { get; }
    public int ExpiryYear { get; }
    public string Currency { get; }
    public int Amount { get; }

    public Payment(Guid paymentReference, Guid merchantId, string merchantReference, PaymentStatus status,
        string cardNumberLastFour, int expiryMonth, int expiryYear, string currency, int amount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(merchantReference);
        ArgumentException.ThrowIfNullOrWhiteSpace(cardNumberLastFour);
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);

        if (paymentReference == Guid.Empty)
        {
            throw new ArgumentException("Payment reference must not be empty.", nameof(paymentReference));
        }

        if (merchantId == Guid.Empty)
        {
            throw new ArgumentException("Merchant ID must not be empty.", nameof(merchantId));
        }

        if (cardNumberLastFour.Length != 4 || !cardNumberLastFour.All(char.IsAsciiDigit))
        {
            throw new ArgumentException("Card suffix must contain exactly four digits.", nameof(cardNumberLastFour));
        }

        if (expiryMonth is < 1 or > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(expiryMonth), "Expiry month must be between 1 and 12.");
        }

        if (expiryYear < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(expiryYear), "Expiry year must be positive.");
        }

        if (!SupportedCurrencies.Contains(currency))
        {
            throw new ArgumentException("Currency is not supported.", nameof(currency));
        }

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Payment amount must be positive.");
        }

        PaymentReference = paymentReference;
        MerchantId = merchantId;
        MerchantReference = merchantReference;
        Status = status;
        CardNumberLastFour = cardNumberLastFour;
        ExpiryMonth = expiryMonth;
        ExpiryYear = expiryYear;
        Currency = currency;
        Amount = amount;
    }
}
