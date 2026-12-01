using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Application.Payments.Abstractions.Acquiring;
using PaymentGateway.Application.Payments.Exceptions;

namespace PaymentGateway.Infrastructure.Acquiring;

public class AcquirerClient(HttpClient httpClient)
    : IAcquirerClient
{
    public async Task<Result<ProcessPaymentResponseDto>> ProcessPayment(ProcessPaymentRequestDto request, CancellationToken cancellationToken)
    {
        AcquirerProcessPaymentRequest acquirerRequest = CreateRequest(request);

        try
        {
            HttpResponseMessage response = await httpClient.PostAsJsonAsync("/payments", acquirerRequest, JsonOptions, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                AcquirerProcessPaymentResponse? acquirerResponse = await response.Content
                    .ReadFromJsonAsync<AcquirerProcessPaymentResponse>(JsonOptions, cancellationToken);

                if (acquirerResponse is null)
                {
                    return Result<ProcessPaymentResponseDto>.Failure("Invalid response from acquirer.", ErrorType.Unknown);
                }

                return Result<ProcessPaymentResponseDto>
                    .Success(new ProcessPaymentResponseDto(acquirerResponse.Authorized, acquirerResponse.AuthorizationCode));

            }

            return response.StatusCode switch
            {
                HttpStatusCode.BadRequest => Result<ProcessPaymentResponseDto>.Failure("Invalid payment request.", ErrorType.InvalidRequest),
                HttpStatusCode.Unauthorized => Result<ProcessPaymentResponseDto>.Failure("Authentication failed.", ErrorType.Unauthorized),
                HttpStatusCode.InternalServerError => Result<ProcessPaymentResponseDto>.Failure("Internal server error.", ErrorType.InternalServerError),
                _ => Result<ProcessPaymentResponseDto>.Failure($"Unexpected error: {response.StatusCode}", ErrorType.Unknown)
            };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AcquirerTimeoutException("Acquirer request timed out.");
        }
        catch (HttpRequestException ex)
        {
            throw new AcquirerUnavailableException("Failed to communicate with acquirer.", ex);
        }
        catch (JsonException ex)
        {
            throw new AcquirerException("Acquirer returned an invalid response.", ex);
        }
    }

    private static AcquirerProcessPaymentRequest CreateRequest(ProcessPaymentRequestDto request)
    {
        return new
        (
            CardNumber: request.CardNumber,
            ExpiryDate: $"{request.ExpiryMonth:D2}/{request.ExpiryYear}",
            Currency: request.Currency,
            Amount: request.Amount,
            Cvv: request.Cvv.ToString("D3")
        );
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };
}