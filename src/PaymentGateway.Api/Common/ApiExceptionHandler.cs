using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

using PaymentGateway.Application.Payments.Exceptions;

namespace PaymentGateway.Api.Common;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            // handle exceptions
            AcquirerUnavailableException => (StatusCodes.Status503ServiceUnavailable, "Acquirer service unavailable"),
            AcquirerTimeoutException => (StatusCodes.Status408RequestTimeout, "Acquirer request timed out"),
            AcquirerException => (StatusCodes.Status500InternalServerError, "Acquirer error"),
            _ => (StatusCodes.Status500InternalServerError, "Internal server error")
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled request exception");
        }

        context.Response.StatusCode = status;

        var problemDetails = new ProblemDetails
        {
            Status = status,
            Title = title
        };

        await context.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}