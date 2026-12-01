using System.Text.Json;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

using PaymentGateway.Api.Common;
using PaymentGateway.Application.Payments.Exceptions;

namespace PaymentGateway.Api.Tests.Common;

public class ApiExceptionHandlerTests
{
    [Theory]
    [InlineData(typeof(AcquirerException), StatusCodes.Status500InternalServerError, "Acquirer error")]
    [InlineData(typeof(AcquirerUnavailableException), StatusCodes.Status503ServiceUnavailable, "Acquirer service unavailable")]
    [InlineData(typeof(AcquirerTimeoutException), StatusCodes.Status408RequestTimeout, "Acquirer request timed out")]
    [InlineData(typeof(InvalidOperationException), StatusCodes.Status500InternalServerError, "Internal server error")]
    public async Task TryHandleAsync_ReturnsMappedProblemDetails(Type exceptionType, int expectedStatus, string expectedTitle)
    {
        Exception exception = exceptionType switch
        {
            _ when exceptionType == typeof(AcquirerTimeoutException) => new AcquirerTimeoutException("timeout"),
            _ when exceptionType == typeof(AcquirerUnavailableException) => new AcquirerUnavailableException("unavailable"),
            _ when exceptionType == typeof(AcquirerException) => new AcquirerException("acquirer"),
            _ => new InvalidOperationException("unexpected")
        };

        var handler = new ApiExceptionHandler(NullLogger<ApiExceptionHandler>.Instance);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var handled = await handler.TryHandleAsync(context, exception, TestContext.Current.CancellationToken);

        Assert.True(handled);
        Assert.Equal(expectedStatus, context.Response.StatusCode);

        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        var content = await reader.ReadToEndAsync(TestContext.Current.CancellationToken);

        var problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content);

        problemDetails.ShouldNotBeNull();
        problemDetails.Status.ShouldBe(expectedStatus);
        problemDetails.Title.ShouldBe(expectedTitle);
    }
}
