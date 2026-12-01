using PaymentGateway.Domain.Payments.Entities;
using PaymentGateway.Domain.Payments.Enums;

namespace PaymentGateway.Application.Tests.Payments;

public class PaymentDomainInvariantTests
{
    [Fact]
    public void Constructor_WhenValuesAreValid_CreatesPayment()
    {
        Payment payment = CreatePayment();

        payment.Amount.ShouldBe(100);
        payment.Currency.ShouldBe("GBP");
        payment.CardNumberLastFour.ShouldBe("0123");
    }

    [Theory]
    [InlineData("123")]
    [InlineData("12a4")]
    public void Constructor_WhenCardSuffixIsNotFourDigits_Throws(string cardSuffix)
    {
        Should.Throw<ArgumentException>(() => CreatePayment(cardNumberLastFour: cardSuffix));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void Constructor_WhenExpiryMonthIsOutsideRange_Throws(int expiryMonth)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => CreatePayment(expiryMonth: expiryMonth));
    }

    [Fact]
    public void Constructor_WhenAmountIsNotPositive_Throws()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => CreatePayment(amount: 0));
    }

    [Fact]
    public void Constructor_WhenCurrencyIsNotSupported_Throws()
    {
        Should.Throw<ArgumentException>(() => CreatePayment(currency: "JPY"));
    }

    private static Payment CreatePayment(string cardNumberLastFour = "0123", int expiryMonth = 12,
        string currency = "GBP", int amount = 100, PaymentStatus status = PaymentStatus.Authorized)
    {
        return new
        (
            paymentReference: Guid.NewGuid(),
            merchantId: Guid.NewGuid(),
            merchantReference: "merchant-reference",
            status: status,
            cardNumberLastFour: cardNumberLastFour,
            expiryMonth: expiryMonth,
            expiryYear: DateTime.UtcNow.Year + 1,
            currency: currency,
            amount: amount
        );
    }
}
