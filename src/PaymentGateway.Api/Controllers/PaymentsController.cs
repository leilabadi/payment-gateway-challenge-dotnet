using MediatR;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

using PaymentGateway.Api.Features.Payments.GetPayment;
using PaymentGateway.Api.Features.Payments.ProcessPayment;
using PaymentGateway.Api.Mapings;
using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Application.Payments.GetPayment;
using PaymentGateway.Application.Payments.ProcessPayment;

namespace PaymentGateway.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class PaymentsController
(
    ISender sender,
    GetPaymentResponseMapper getPaymentResponseMapper,
    PostPaymentResponseMapper postPaymentResponseMapper
) : Controller
{
    private static readonly Dictionary<ErrorType, int> ErrorStatusCodes = new()
    {
        [ErrorType.InvalidRequest] = StatusCodes.Status400BadRequest,
        [ErrorType.Unauthorized] = StatusCodes.Status401Unauthorized,
        [ErrorType.InternalServerError] = StatusCodes.Status500InternalServerError,
        [ErrorType.AcquirerUnavailable] = StatusCodes.Status503ServiceUnavailable,
        [ErrorType.Conflict] = StatusCodes.Status409Conflict
    };

    [HttpGet("{id:guid}", Name = nameof(GetPaymentAsync))]
    [ProducesResponseType<GetPaymentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<GetPaymentResponse>> GetPaymentAsync(Guid id, CancellationToken cancellationToken)
    {
        GetPaymentResult? response = await sender.Send(new GetPaymentQuery(id), cancellationToken);

        if (response == null)
        {
            return new NotFoundObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Payment not found"
            });
        }

        return new OkObjectResult(getPaymentResponseMapper.ToContract(response));
    }

    [HttpPost()]
    [ProducesResponseType<PostPaymentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<PostPaymentResponse>> PostPaymentAsync(PostPaymentRequest request, CancellationToken cancellationToken)
    {
        ProcessPaymentCommand command = new
        (
            IdempotencyKey: request.IdempotencyKey,
            CardNumber: request.CardNumber,
            ExpiryMonth: request.ExpiryMonth,
            ExpiryYear: request.ExpiryYear,
            Amount: request.Amount,
            Currency: request.Currency,
            Cvv: request.Cvv
        );

        Result<ProcessPaymentResult> response = await sender.Send(command, cancellationToken);

        if (response.IsSuccess)
        {
            PostPaymentResponse paymentResponse = postPaymentResponseMapper.ToContract(response.Value!);
            return CreatedAtRoute(nameof(GetPaymentAsync), new { id = paymentResponse.Id }, paymentResponse);
        }

        int statusCode = ErrorStatusCodes.TryGetValue(response.Error!.Type, out int mappedStatusCode)
            ? mappedStatusCode
            : StatusCodes.Status500InternalServerError;

        return new ObjectResult(new ProblemDetails
        {
            Status = statusCode,
            Title = response.Error.Message
        })
        {
            StatusCode = statusCode
        };
    }
}