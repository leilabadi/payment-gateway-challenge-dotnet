using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Application.Payments.Abstractions.Acquiring;
using PaymentGateway.Application.Payments.GetPayment;
using PaymentGateway.Application.Payments.ProcessPayment;
using PaymentGateway.Domain.Payments.Enums;
using PaymentGateway.Infrastructure.Persistence.Idempotency;
using PaymentGateway.Infrastructure.Persistence.Payments;

namespace PaymentGateway.Application.Tests.Payments.ProcessPayment;

public class ProcessPaymentHandlerTests
{
    private const string ValidCardNumber = "2222405343248877";
    private const string DeclinedCardNumber = "2222405343248878";
    private static readonly Guid MerchantId = Guid.NewGuid();

    private readonly Mock<IAcquirerClient> _acquirerClient = new();
    private readonly PaymentRepository _paymentRepository = new(new PaymentPersistenceMapper());
    private readonly IdempotencyRecordRepository _idempotencyRecordRepository = new(new IdempotencyPersistenceMapper());
    private readonly Mock<ICurrentMerchant> _currentMerchant = new();
    private readonly ProcessPaymentCommandHandler _sut;

    public ProcessPaymentHandlerTests()
    {
        _acquirerClient
            .Setup(client => client.ProcessPayment(It.IsAny<ProcessPaymentRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProcessPaymentRequestDto request, CancellationToken _) =>
                Result<ProcessPaymentResponseDto>.Success(new ProcessPaymentResponseDto(request.CardNumber[^1] % 2 == 1, null)));

        _currentMerchant.Setup(merchant => merchant.GetMerchantId()).Returns(MerchantId);

        _sut = new ProcessPaymentCommandHandler(_acquirerClient.Object, _paymentRepository, _idempotencyRecordRepository,
            new ProcessPaymentMapper(), _currentMerchant.Object, new ProcessPaymentCommandValidator());
    }

    [Fact]
    public async Task Handle_WhenValidNonDuplicatePayment_ReturnsAuthorizedAndForwardsFullCardData()
    {
        // Arrange
        ProcessPaymentCommand command = CreateCommand(Guid.NewGuid(), ValidCardNumber, 100);

        // Act
        Result<ProcessPaymentResult> result = await _sut.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value!.Status.ShouldBe(PaymentStatus.Authorized);
        result.Value.CardNumberLastFour.ShouldBe("8877");

        _acquirerClient.Verify(client => client.ProcessPayment(
            It.Is<ProcessPaymentRequestDto>(request => request.CardNumber == ValidCardNumber && request.Cvv == "0123"),
            It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task Handle_WhenAcquirerDeclines_ReturnsDeclined()
    {
        // Arrange
        ProcessPaymentCommand command = CreateCommand(Guid.NewGuid(), DeclinedCardNumber, 100);

        // Act
        Result<ProcessPaymentResult> result = await _sut.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value!.Status.ShouldBe(PaymentStatus.Declined);
    }

    [Fact]
    public async Task Handle_WhenPaymentIsDuplicate_ReturnsPreviousResultWithoutCallingAcquirerAgain()
    {
        // Arrange
        ProcessPaymentCommand command = CreateCommand(Guid.NewGuid(), ValidCardNumber, 100);

        // Act
        Result<ProcessPaymentResult> firstResult = await _sut.Handle(command, TestContext.Current.CancellationToken);
        Result<ProcessPaymentResult> duplicateResult = await _sut.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        duplicateResult.IsSuccess.ShouldBeTrue();
        duplicateResult.Value.ShouldBe(firstResult.Value);

        _acquirerClient.Verify(client => client.ProcessPayment(It.IsAny<ProcessPaymentRequestDto>(), It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task Handle_WhenExistingKeyHasNoCompletedPayment_ReturnsConflictWithoutCallingAcquirer()
    {
        // Arrange
        Guid key = Guid.NewGuid();
        Guid paymentReference = Guid.NewGuid();

        await _idempotencyRecordRepository
            .GetOrAddAsync(new IdempotencyRecordDto(key, MerchantId, paymentReference), TestContext.Current.CancellationToken);

        // Act
        Result<ProcessPaymentResult> result = await _sut
            .Handle(CreateCommand(key, ValidCardNumber, 100), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeFalse();
        result.Error!.Type.ShouldBe(ErrorType.Conflict);

        _acquirerClient.Verify(client => client.ProcessPayment(It.IsAny<ProcessPaymentRequestDto>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Theory]
    [InlineData("123", "0123", 100, "GBP")]
    [InlineData("2222405343248877x", "0123", 100, "GBP")]
    [InlineData("2222 4053 4324 8877", "0123", 100, "GBP")]
    [InlineData("2222405343248877", "12", 100, "GBP")]
    [InlineData("2222405343248877", "0123", 0, "GBP")]
    [InlineData("2222405343248877", "0123", 100, "XYZ")]
    public async Task Handle_WhenRequestIsInvalid_RejectsBeforeCallingAcquirer(string cardNumber, string cvv, int amount, string currency)
    {
        // Arrange
        ProcessPaymentCommand command = CreateCommand(Guid.NewGuid(), cardNumber, amount) with { Cvv = cvv, Currency = currency };

        // Act
        Result<ProcessPaymentResult> result = await _sut.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeFalse();
        result.Error!.Type.ShouldBe(ErrorType.InvalidRequest);

        _acquirerClient.Verify(client => client.ProcessPayment(It.IsAny<ProcessPaymentRequestDto>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Theory]
    [InlineData("12345678901231")]
    [InlineData("1234567890123456789")]
    public async Task Handle_WhenCardNumberIsAtSupportedLength_AcceptsPayment(string cardNumber)
    {
        // Arrange and Act
        Result<ProcessPaymentResult> result = await _sut
            .Handle(CreateCommand(Guid.NewGuid(), cardNumber, 100), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_WhenExpiryIsInvalid_RejectsBeforeCallingAcquirer()
    {
        // Arrange
        DateTime pastDate = DateTime.UtcNow.AddYears(-2);

        ProcessPaymentCommand command = CreateCommand(Guid.NewGuid(), ValidCardNumber, 100) with
        {
            ExpiryMonth = pastDate.Month,
            ExpiryYear = pastDate.Year
        };

        // Act
        Result<ProcessPaymentResult> result = await _sut.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.ShouldBeFalse();
        result.Error!.Type.ShouldBe(ErrorType.InvalidRequest);

        _acquirerClient.Verify(client => client.ProcessPayment(It.IsAny<ProcessPaymentRequestDto>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    private static ProcessPaymentCommand CreateCommand(Guid idempotencyKey, string cardNumber, int amount)
    {
        return new ProcessPaymentCommand
        (
            IdempotencyKey: idempotencyKey,
            CardNumber: cardNumber,
            ExpiryMonth: DateTime.UtcNow.Month,
            ExpiryYear: DateTime.UtcNow.Year + 2,
            Currency: "GBP",
            Amount: amount,
            Cvv: "0123"
        );
    }
}
