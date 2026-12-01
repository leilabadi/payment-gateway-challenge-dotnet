using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Infrastructure.Persistence.Idempotency;
using PaymentGateway.Infrastructure.Persistence.Payments;

namespace PaymentGateway.Application.Tests.Persistence;

public class IdempotencyRecordRepositoryTests
{
    private readonly IdempotencyRecordRepository _sut = new(new IdempotencyPersistenceMapper());

    [Fact]
    public async Task GetOrAddAsync_WhenKeyIsNew_CreatesRecord()
    {
        // Arrange
        Guid idempotencyKey = Guid.NewGuid();
        Guid merchantId = Guid.NewGuid();
        IdempotencyRecordDto idempotencyRecord = CreateRecord(idempotencyKey, merchantId);

        // Act
        (IdempotencyRecordDto result, bool isCreated) = await _sut
            .GetOrAddAsync(idempotencyRecord, TestContext.Current.CancellationToken);

        // Assert
        isCreated.ShouldBeTrue();
        result.Key.ShouldBe(idempotencyRecord.Key);
        result.MerchantId.ShouldBe(idempotencyRecord.MerchantId);
        result.PaymentReference.ShouldBe(idempotencyRecord.PaymentReference);
    }

    [Fact]
    public async Task GetOrAddAsync_WhenKeyAndMerchantAlreadyExist_ReturnsExistingRecord()
    {
        // Arrange
        Guid idempotencyKey = Guid.NewGuid();
        Guid merchantId = Guid.NewGuid();
        IdempotencyRecordDto idempotencyRecord = CreateRecord(idempotencyKey, merchantId);

        // Create the record first
        await _sut.GetOrAddAsync(idempotencyRecord, TestContext.Current.CancellationToken);

        // Act
        (IdempotencyRecordDto result, bool isCreated) = await _sut
            .GetOrAddAsync(idempotencyRecord, TestContext.Current.CancellationToken);

        // Assert
        isCreated.ShouldBeFalse();
        result.PaymentReference.ShouldBe(idempotencyRecord.PaymentReference);
    }

    [Fact]
    public async Task GetOrAddAsync_WhenKeyBelongsToAnotherMerchant_CreatesSeparateRecord()
    {
        // Arrange
        Guid idempotencyKey = Guid.NewGuid();
        Guid merchantId = Guid.NewGuid();
        IdempotencyRecordDto idempotencyRecord = CreateRecord(idempotencyKey, merchantId);

        await _sut.GetOrAddAsync(idempotencyRecord, TestContext.Current.CancellationToken);

        // Act - Create a new record with the same idempotency key but a different merchantId
        (_, bool isCreated) = await _sut
            .GetOrAddAsync(CreateRecord(idempotencyKey, Guid.NewGuid()), TestContext.Current.CancellationToken);

        // Assert
        isCreated.ShouldBeTrue();
    }

    [Fact]
    public async Task GetOrAddAsync_WhenCalledConcurrently_CreatesOnlyOneRecord()
    {
        // Arrange
        IdempotencyRecordDto firstRequest = CreateRecord(Guid.NewGuid(), Guid.NewGuid());
        IdempotencyRecordDto duplicateRequest = firstRequest with { PaymentReference = Guid.NewGuid() };

        // Act
        var results = await Task.WhenAll(
            _sut.GetOrAddAsync(firstRequest, TestContext.Current.CancellationToken),
            _sut.GetOrAddAsync(duplicateRequest, TestContext.Current.CancellationToken));

        // Assert
        results.Count(result => result.IsCreated).ShouldBe(1);
        // Both requests should return the same record
        results[0].Record.PaymentReference.ShouldBe(results[1].Record.PaymentReference);
    }

    private static IdempotencyRecordDto CreateRecord(Guid key, Guid merchantId)
    {
        return new IdempotencyRecordDto
        (
            Key: key,
            MerchantId: merchantId,
            PaymentReference: Guid.NewGuid()
        );
    }
}
