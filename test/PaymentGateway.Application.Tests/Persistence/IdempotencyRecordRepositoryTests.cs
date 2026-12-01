using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Infrastructure.Persistence.Idempotency;
using PaymentGateway.Infrastructure.Persistence.Payments;

namespace PaymentGateway.Application.Tests.Persistence;

public class IdempotencyRecordRepositoryTests
{
    private readonly IdempotencyRecordRepository _sut;

    public IdempotencyRecordRepositoryTests()
    {
        _sut = new IdempotencyRecordRepository(new IdempotencyPersistenceMapper());
    }

    [Fact]
    public async Task GetByKeyAsync_WhenMerchantMatches_ReturnsRecord()
    {
        // Arrange
        Guid key = Guid.NewGuid();
        Guid merchantId = Guid.NewGuid();

        IdempotencyRecordDto dto = CreateIdempotencyRecord(key, merchantId);

        var addedRecord = await _sut.AddAsync(dto, TestContext.Current.CancellationToken);

        // Act
        IdempotencyRecordDto? result = await _sut.GetByKeyAsync(key, merchantId, TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBe(dto with { Id = addedRecord.Id });
    }

    [Fact]
    public async Task GetByKeyAsync_WhenMerchantDoesNotMatch_ReturnsNull()
    {
        // Arrange
        Guid key = Guid.NewGuid();
        Guid merchantId = Guid.NewGuid();
        Guid unknownMerchantId = Guid.NewGuid();

        IdempotencyRecordDto dto = CreateIdempotencyRecord(key, merchantId);

        await _sut.AddAsync(dto, TestContext.Current.CancellationToken);

        // Act
        IdempotencyRecordDto? result = await _sut.GetByKeyAsync(key, unknownMerchantId, TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public async Task GetByKeyAsync_WhenIdempotencyRecordDoesNotExist_ReturnsNull()
    {
        // Arrange
        Guid key = Guid.NewGuid();
        Guid merchantId = Guid.NewGuid();
        Guid unknownKey = Guid.NewGuid();

        // Act
        IdempotencyRecordDto? result = await _sut.GetByKeyAsync(unknownKey, merchantId, TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBeNull();
    }

    private static IdempotencyRecordDto CreateIdempotencyRecord(Guid key, Guid merchantId)
    {
        return new
        (
            Key: key,
            MerchantId: merchantId,
            PaymentReference: Guid.NewGuid()
        );
    }
}
