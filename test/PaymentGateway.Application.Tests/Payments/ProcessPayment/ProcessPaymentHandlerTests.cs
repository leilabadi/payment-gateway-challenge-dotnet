using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Application.Payments.Abstractions.Acquiring;
using PaymentGateway.Application.Payments.GetPayment;
using PaymentGateway.Application.Payments.ProcessPayment;
using PaymentGateway.Domain.Payments.Enums;

namespace PaymentGateway.Application.Tests.Payments.ProcessPayment;

public class ProcessPaymentHandlerTests
{
    private const string ValidCardNumber = "2222 4053 4324 8877";
    private const string InvalidCardNumber = "4242 4242 4242 4242";
    private const string AuthorizedPaymentReference = "0bb07405-6d44-4b50-a14f-7ae0beff13ad";

    private readonly Mock<IAcquirerClient> _mockAcquirerClient;
    private readonly Mock<IPaymentRepository> _paymentRepository;
    private readonly Mock<IIdempotencyRecordRepository> _idempotencyRecordRepository;
    private readonly Mock<ProcessPaymentMapper> _processPaymentMapper;
    private readonly Mock<ICurrentMerchant> _currentMerchant;
    private readonly ProcessPaymentCommandHandler _sut;

    public ProcessPaymentHandlerTests()
    {
        _mockAcquirerClient = new Mock<IAcquirerClient>();

        _mockAcquirerClient.Setup(client => client.ProcessPayment(It.Is<ProcessPaymentRequestDto>(request =>
                request.CardNumber == ValidCardNumber), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ProcessPaymentResponseDto>.Success(new ProcessPaymentResponseDto(true, AuthorizedPaymentReference)));

        _mockAcquirerClient.Setup(client => client.ProcessPayment(It.Is<ProcessPaymentRequestDto>(request =>
                request.CardNumber == InvalidCardNumber), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ProcessPaymentResponseDto>.Success(new ProcessPaymentResponseDto(false, null)));

        _paymentRepository = new Mock<IPaymentRepository>();
        _idempotencyRecordRepository = new Mock<IIdempotencyRecordRepository>();
        _processPaymentMapper = new Mock<ProcessPaymentMapper>();
        _currentMerchant = new Mock<ICurrentMerchant>();

        _sut = new ProcessPaymentCommandHandler(_mockAcquirerClient.Object, _paymentRepository.Object,
            _idempotencyRecordRepository.Object, _processPaymentMapper.Object, _currentMerchant.Object);
    }

    [Fact]
    public async Task Handle_WhenValidNonDuplicatePayment_ReturnsAuthorized()
    {
        // Arrange
        ProcessPaymentCommand command = CreateProcessPaymentCommand(Guid.NewGuid(), ValidCardNumber, 100);

        // Act
        Result<ProcessPaymentResult> result = await _sut.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value.Status.ShouldBe(PaymentStatus.Authorized);
    }

    [Fact]
    public async Task Handle_WhenAcquirerReturnsUnauthorized_ReturnsDeclined()
    {
        // Arrange
        ProcessPaymentCommand command = CreateProcessPaymentCommand(Guid.NewGuid(), InvalidCardNumber, 100);

        // Act - 2nd processing should fail
        Result<ProcessPaymentResult> result = await _sut.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value.Status.ShouldBe(PaymentStatus.Declined);
    }

    [Fact]
    public async Task Handle_WhenPaymentIsDuplicate_ReturnsThePreviousResult()
    {
        // Arrange
        ProcessPaymentCommand command = CreateProcessPaymentCommand(Guid.NewGuid(), ValidCardNumber, 100);

        // Process payment once
        Result<ProcessPaymentResult> result = await _sut.Handle(command, TestContext.Current.CancellationToken);
        result.ShouldNotBeNull();
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value.Status.ShouldBe(PaymentStatus.Authorized);

        // Act - 2nd processing should fail
        result = await _sut.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value.Status.ShouldBe(PaymentStatus.Authorized);
    }

    private static ProcessPaymentCommand CreateProcessPaymentCommand(Guid idempotencyKey, string cardNumber, int amount)
    {
        var expiryDate = DateTime.Now.AddYears(2);

        return new ProcessPaymentCommand
        (
            IdempotencyKey: idempotencyKey,
            CardNumber: cardNumber,
            ExpiryMonth: expiryDate.Month,
            ExpiryYear: expiryDate.Year,
            Currency: "GBP",
            Amount: amount,
            Cvv: 999
        );
    }
}
