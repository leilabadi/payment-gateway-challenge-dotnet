using System.Net;
using System.Text;
using System.Text.Json;

using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Application.Payments.Abstractions.Acquiring;
using PaymentGateway.Application.Payments.Exceptions;
using PaymentGateway.Infrastructure.Acquiring;

namespace PaymentGateway.Application.Tests.Payments;

public class AcquirerClientTests : IAsyncLifetime
{
    private const string ValidCardNumber = "2222405343248877";
    private const string AuthorizedPaymentReference = "0bb07405-6d44-4b50-a14f-7ae0beff13ad";

    private StubHttpMessageHandler _httpMessageHandler = null!;
    private HttpClient _httpClient = null!;

    public ValueTask InitializeAsync()
    {
        _httpMessageHandler = new StubHttpMessageHandler();
        _httpClient = new HttpClient(_httpMessageHandler)
        {
            BaseAddress = new Uri("https://test")
        };

        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        _httpClient.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task ProcessPayment_WhenAcquirerAuthorizes_ReturnsSuccess()
    {
        // Arrange
        AcquirerProcessPaymentResponse response = new(true, AuthorizedPaymentReference);
        string jsonResponse = JsonSerializer.Serialize(response, JsonOptions);

        _httpMessageHandler.SetResponse(HttpStatusCode.OK, jsonResponse);
        var sut = new AcquirerClient(_httpClient);

        // Act
        var result = await sut.ProcessPayment(CreateRequest(), TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        result.IsSuccess.ShouldBeTrue();
        result.Error.ShouldBeNull();
        result.Value.ShouldNotBeNull();
        result.Value.Authorized.ShouldBe(true);
        result.Value.AuthorizationCode.ShouldBe(AuthorizedPaymentReference);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "Invalid payment request.", ErrorType.InvalidRequest)]
    [InlineData(HttpStatusCode.Unauthorized, "Authentication failed.", ErrorType.Unauthorized)]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Acquirer service unavailable.", ErrorType.AcquirerUnavailable)]
    [InlineData(HttpStatusCode.InternalServerError, "Internal server error.", ErrorType.InternalServerError)]
    [InlineData(HttpStatusCode.Forbidden, "Unexpected error: Forbidden", ErrorType.Unknown)]
    public async Task ProcessPayment_WhenAcquirerReturnsError_ReturnsFailure(HttpStatusCode statusCode, string expectedError, ErrorType errorType)
    {
        // Arrange
        _httpMessageHandler.SetResponse(statusCode, "{}");
        var sut = new AcquirerClient(_httpClient);

        // Act
        var result = await sut.ProcessPayment(CreateRequest(), TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        result.IsSuccess.ShouldBeFalse();
        result.Error.ShouldNotBeNull();
        result.Error.Type.ShouldBe(errorType);
        result.Error.Message.ShouldBe(expectedError);
        result.Value.ShouldBeNull();
    }

    [Fact]
    public async Task ProcessPayment_WhenResponseIsEmpty_ReturnsFailure()
    {
        // Arrange
        _httpMessageHandler.SetResponse(HttpStatusCode.OK, "null");
        var sut = new AcquirerClient(_httpClient);

        // Act
        var result = await sut.ProcessPayment(CreateRequest(), TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        result.IsSuccess.ShouldBeFalse();
        result.Error.ShouldNotBeNull();
        result.Error.Type.ShouldBe(ErrorType.Unknown);
        result.Error.Message.ShouldBe("Invalid response from acquirer.");
        result.Value.ShouldBeNull();
    }

    [Fact]
    public async Task ProcessPayment_WhenConnectionFails_ReturnsUnavailableException()
    {
        // Arrange
        _httpMessageHandler.SetException(new HttpRequestException("offline"));
        var sut = new AcquirerClient(_httpClient);

        // Act & Assert
        await Assert.ThrowsAsync<AcquirerUnavailableException>(() => sut.ProcessPayment(CreateRequest(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ProcessPayment_WhenTimeoutOccurs_ReturnsTimeoutException()
    {
        // Arrange
        _httpMessageHandler.SetException(new TaskCanceledException("timed out"));
        var sut = new AcquirerClient(_httpClient);

        // Act & Assert
        await Assert.ThrowsAsync<AcquirerTimeoutException>(() => sut.ProcessPayment(CreateRequest(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ProcessPayment_WhenResponseIsInvalidJson_ReturnsAcquirerException()
    {
        // Arrange
        _httpMessageHandler.SetResponse(HttpStatusCode.OK, "{invalid");
        var sut = new AcquirerClient(_httpClient);

        // Act & Assert
        await Assert.ThrowsAsync<AcquirerException>(() => sut.ProcessPayment(CreateRequest(), TestContext.Current.CancellationToken));
    }

    // Helper methods

    private static ProcessPaymentRequestDto CreateRequest()
    {
        return new
        (
            CardNumber: ValidCardNumber,
            ExpiryMonth: DateTime.UtcNow.Month,
            ExpiryYear: DateTime.UtcNow.Year + 2,
            Currency: "GBP",
            Amount: 100,
            Cvv: "123"
        );
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    private class StubHttpMessageHandler : HttpMessageHandler
    {
        private Func<HttpRequestMessage, HttpResponseMessage> _send = _ =>
            throw new InvalidOperationException("The HTTP response has not been configured.");

        public void SetResponse(HttpStatusCode statusCode, string content)
        {
            _send = _ => new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(content, Encoding.UTF8, "application/json")
            };
        }

        public void SetException(Exception exception)
        {
            _send = _ => throw exception;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            HttpResponseMessage response = _send(request);
            return Task.FromResult(response);
        }
    }
}
