namespace PaymentGateway.Application.Payments.Abstractions.Acquiring;

public interface IAcquirerClient
{
    Task<Result<ProcessPaymentResponseDto>> ProcessPayment(ProcessPaymentRequestDto request, CancellationToken cancellationToken);
}
