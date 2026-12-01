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
        PaymentDto? result = await _sut.GetByPaymentReferenceAsync(reference, TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBe(dto with { Id = addedPayment.Id });
    }

    [Fact]
    public async Task GetByPaymentReferenceAsync_WhenPaymentDoesNotExist_ReturnsNull()
    {
        // Arrange
        Guid unknownReference = Guid.NewGuid();

        // Act
        PaymentDto? result = await _sut.GetByPaymentReferenceAsync(unknownReference, TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBeNull();
    }

    private static PaymentDto CreatePayment(Guid reference)
    {
        DateTime expiryDate = DateTime.Now.AddYears(2);

        return new PaymentDto
        (
            PaymentReference: reference,
            MerchantId: Guid.NewGuid(),
            MerchantReference: "merchant-reference",
            Status: PaymentStatus.Authorized,
            CardNumberLastFour: "8877",
            ExpiryMonth: expiryDate.Month,
            ExpiryYear: expiryDate.Year,
            Currency: "GBP",
            Amount: 100
        );
    }
}
