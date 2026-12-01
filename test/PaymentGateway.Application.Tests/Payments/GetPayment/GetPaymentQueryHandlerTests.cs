using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Application.Payments.GetPayment;
using PaymentGateway.Domain.Payments.Entities;
using PaymentGateway.Domain.Payments.Enums;

namespace PaymentGateway.Application.Tests.Payments.GetPayment;

public class GetPaymentQueryHandlerTests
{
    private readonly Mock<IPaymentRepository> _paymentRepositoryMock;
    private readonly Mock<GetPaymentMapper> _getPaymentMapperMock;
    private readonly Mock<ICurrentMerchant> _currentMerchantMock;
    private readonly GetPaymentQueryHandler _sut;
    private readonly Guid _merchantId = Guid.NewGuid();

    public GetPaymentQueryHandlerTests()
    {
        _paymentRepositoryMock = new Mock<IPaymentRepository>();
        _getPaymentMapperMock = new Mock<GetPaymentMapper>();
        _currentMerchantMock = new Mock<ICurrentMerchant>();
        _currentMerchantMock.Setup(merchant => merchant.GetMerchantId()).Returns(_merchantId);
        _sut = new GetPaymentQueryHandler(_paymentRepositoryMock.Object, _getPaymentMapperMock.Object, _currentMerchantMock.Object);
    }

    [Fact]
    public async Task Handle_WhenPaymentExists_ReturnsIt()
    {
        // Arrange
        var query = new GetPaymentQuery(Guid.NewGuid());

        // Returning a matching payment
        _paymentRepositoryMock
            .Setup(x => x.GetByPaymentReferenceAsync(It.IsAny<Guid>(), _merchantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreatePayment(query.PaymentReference));

        // Act
        var result = await _sut.Handle(query, TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        result.PaymentReference.ShouldBe(query.PaymentReference);

        _paymentRepositoryMock.Verify(x => x.GetByPaymentReferenceAsync(
            It.Is<Guid>(x => x == query.PaymentReference), _merchantId, TestContext.Current.CancellationToken), Times.Once());
    }

    [Fact]
    public async Task Handle_WhenPaymentDoesNotExists_ReturnsNull()
    {
        // Arrange
        var query = new GetPaymentQuery(Guid.NewGuid());

        // Returning null to simulate non-existing payment
        _paymentRepositoryMock
            .Setup(x => x.GetByPaymentReferenceAsync(It.IsAny<Guid>(), _merchantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PaymentDto?)null);

        // Act
        var result = await _sut.Handle(query, TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBeNull();
        _paymentRepositoryMock.Verify(x => x.GetByPaymentReferenceAsync(
            It.Is<Guid>(x => x == query.PaymentReference), _merchantId, TestContext.Current.CancellationToken), Times.Once());
    }

    private static PaymentDto CreatePayment(Guid paymentReference)
    {
        return new PaymentDto
        (
            PaymentReference: paymentReference,
            MerchantId: Guid.NewGuid(),
            MerchantReference: "some-reference",
            Status: PaymentStatus.Authorized,
            CardNumberLastFour: "1234",
            ExpiryMonth: DateTime.UtcNow.Month,
            ExpiryYear: DateTime.UtcNow.Year + 2,
            Currency: "GBP",
            Amount: 100
        );
    }
}
