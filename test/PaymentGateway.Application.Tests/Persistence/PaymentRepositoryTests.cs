using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Domain.Payments.Enums;
using PaymentGateway.Infrastructure.Persistence.Payments;

namespace PaymentGateway.Application.Tests.Persistence;

public class PaymentRepositoryTests
{
    private readonly PaymentRepository _sut;

    public PaymentRepositoryTests()
    {
        _sut = new PaymentRepository(new PaymentPersistenceMapper());
    }

    [Fact]
    public async Task GetByIdAsync_WhenPaymentExists_ReturnsPayment()
    {
        // Arrange
        Guid reference = Guid.NewGuid();
        PaymentDto dto = CreatePayment(reference);

        var addedPayment = await _sut.AddAsync(dto, TestContext.Current.CancellationToken);

        // Act
        PaymentDto? result = await _sut.GetByIdAsync(addedPayment.Id!.Value, TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBe(dto with { Id = addedPayment.Id });
    }

    [Fact]
    public async Task GetByIdAsync_WhenPaymentDoesNotExist_ReturnsNull()
    {
        // Arrange
        int unknownId = 1000;

        // Act
        PaymentDto? result = await _sut.GetByIdAsync(unknownId, TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public async Task GetByPaymentReferenceAsync_WhenPaymentExists_ReturnsPayment()
    {
        // Arrange
        Guid reference = Guid.NewGuid();
        PaymentDto dto = CreatePayment(reference);

        var addedPayment = await _sut.AddAsync(dto, TestContext.Current.CancellationToken);

        // Act
        PaymentDto? result = await _sut.GetByPaymentReferenceAsync(reference, dto.MerchantId, TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBe(dto with { Id = addedPayment.Id });
    }

    [Fact]
    public async Task GetByPaymentReferenceAsync_WhenPaymentDoesNotExist_ReturnsNull()
    {
        // Arrange
        Guid unknownReference = Guid.NewGuid();
        Guid merchantId = Guid.NewGuid();

        // Act
        PaymentDto? result = await _sut.GetByPaymentReferenceAsync(unknownReference, merchantId, TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public async Task GetByPaymentReferenceAsync_WhenMerchantDoesNotOwnPayment_ReturnsNull()
    {
        // Arrange
        PaymentDto payment = CreatePayment(Guid.NewGuid());

        await _sut.AddAsync(payment, TestContext.Current.CancellationToken);

        // Act
        PaymentDto? result = await _sut
            .GetByPaymentReferenceAsync(payment.PaymentReference, Guid.NewGuid(), TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBeNull();
    }

    private static PaymentDto CreatePayment(Guid reference)
    {
        return new PaymentDto
        (
            PaymentReference: reference,
            MerchantId: Guid.NewGuid(),
            MerchantReference: "merchant-reference",
            Status: PaymentStatus.Authorized,
            CardNumberLastFour: "8877",
            ExpiryMonth: DateTime.UtcNow.Month,
            ExpiryYear: DateTime.UtcNow.Year + 2,
            Currency: "GBP",
            Amount: 100
        );
    }
}
