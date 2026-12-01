using MediatR;

using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Application.Payments.Abstractions.Acquiring;
using PaymentGateway.Application.Payments.GetPayment;
using PaymentGateway.Domain.Payments.Entities;
using PaymentGateway.Domain.Payments.Enums;

namespace PaymentGateway.Application.Payments.ProcessPayment;

public record ProcessPaymentCommand
(
    Guid IdempotencyKey,
    string CardNumber,
    int ExpiryMonth,
    int ExpiryYear,
    string Currency,
    int Amount,
    int Cvv
) : IRequest<Result<ProcessPaymentResult>>;

public record ProcessPaymentResult
(
    Guid IdempotencyKey,
    Guid PaymentReference,
    Guid MerchantReference,
    PaymentStatus Status,
    string CardNumberLastFour,
    int ExpiryMonth,
    int ExpiryYear,
    string Currency,
    int Amount
);

public class ProcessPaymentCommandHandler
(
    IAcquirerClient acquirerClient,
    IPaymentRepository paymentRepository,
    IIdempotencyRecordRepository idempotencyRecordRepository,
    ProcessPaymentMapper processPaymentMapper,
    ICurrentMerchant currentMerchant
)
    : IRequestHandler<ProcessPaymentCommand, Result<ProcessPaymentResult>>
{
    public async Task<Result<ProcessPaymentResult>> Handle(ProcessPaymentCommand request, CancellationToken cancellationToken)
    {
        Guid merchantId = currentMerchant.GetMerchantId();

        IdempotencyRecordDto? idempotencyRecord = await idempotencyRecordRepository
            .GetByKeyAsync(request.IdempotencyKey, merchantId, cancellationToken);

        // Idempotency check - without using the Outbox pattern for API calls, this is not guaranteed to be idempotent
        if (idempotencyRecord != null)
        {
            PaymentDto? existingPaymentDto = await paymentRepository
                .GetByPaymentReferenceAsync(idempotencyRecord.PaymentReference, cancellationToken);

            if (existingPaymentDto != null)
            {
                // We have already processed this payment, return the existing payment details
                return Result<ProcessPaymentResult>.Success(CreateResult(request.IdempotencyKey, existingPaymentDto));
            }
        }

        Guid paymentReference = Guid.NewGuid();

        IdempotencyRecordDto idempotencyRecordDto = new
        (
            Key: request.IdempotencyKey,
            MerchantId: merchantId,
            PaymentReference: paymentReference
        );

        // Create a new idempotency record
        await idempotencyRecordRepository.AddAsync(idempotencyRecordDto, cancellationToken);
        ProcessPaymentRequestDto acquirerRequest = CreateRequest(request);

        // Call the acquirer to process the payment
        // This should be implemented using the Outbox pattern to ensure reliability and consistency
        Result<ProcessPaymentResponseDto> acquirerResult = await acquirerClient
            .ProcessPayment(acquirerRequest, cancellationToken);

        // If the acquirer response is not successful, return the error message
        if (!acquirerResult.IsSuccess)
        {
            return Result<ProcessPaymentResult>.Failure(acquirerResult.Error!);
        }

        Payment payment = CreatePayment(request, acquirerResult, merchantId, paymentReference);

        PaymentDto paymentDto = processPaymentMapper.ToDto(payment);

        await paymentRepository.AddAsync(paymentDto, cancellationToken);

        return Result<ProcessPaymentResult>.Success(CreateResult(request.IdempotencyKey, merchantId, paymentReference, payment));
    }

    private static ProcessPaymentRequestDto CreateRequest(ProcessPaymentCommand request)
    {
        return new
        (
            CardNumber: request.CardNumber,
            ExpiryMonth: request.ExpiryMonth,
            ExpiryYear: request.ExpiryYear,
            Currency: request.Currency,
            Amount: request.Amount,
            Cvv: request.Cvv
        );
    }

    private static Payment CreatePayment(ProcessPaymentCommand request, Result<ProcessPaymentResponseDto> acquirerResult, Guid merchantId, Guid paymentReference)
    {
        PaymentStatus paymentStatus = acquirerResult.Value!.Authorized == true
            ? PaymentStatus.Authorized
            : PaymentStatus.Declined;

        return new()
        {
            PaymentReference = paymentReference,
            MerchantId = merchantId,
            Status = paymentStatus,
            CardNumberLastFour = request.CardNumber[^4..],
            ExpiryMonth = request.ExpiryMonth,
            ExpiryYear = request.ExpiryYear,
            Currency = request.Currency,
            Amount = request.Amount
        };
    }

    // Manually mapping the payment to prevent accidental exposure of sensitive information
    private static ProcessPaymentResult CreateResult(Guid idempotencyKey, PaymentDto existingPaymentDto)
    {
        return new ProcessPaymentResult
        (
            IdempotencyKey: idempotencyKey,
            PaymentReference: existingPaymentDto.PaymentReference,
            MerchantReference: existingPaymentDto.MerchantId,
            Status: existingPaymentDto.Status,
            CardNumberLastFour: existingPaymentDto.CardNumberLastFour,
            ExpiryMonth: existingPaymentDto.ExpiryMonth,
            ExpiryYear: existingPaymentDto.ExpiryYear,
            Currency: existingPaymentDto.Currency,
            Amount: existingPaymentDto.Amount
        );
    }

    // Manually mapping the payment to prevent accidental exposure of sensitive information
    private static ProcessPaymentResult CreateResult(Guid idempotencyKey, Guid merchantId, Guid paymentReference, Payment payment)
    {
        return new ProcessPaymentResult
        (
            IdempotencyKey: idempotencyKey,
            PaymentReference: paymentReference,
            MerchantReference: merchantId,
            Status: payment.Status,
            CardNumberLastFour: payment.CardNumberLastFour,
            ExpiryMonth: payment.ExpiryMonth,
            ExpiryYear: payment.ExpiryYear,
            Currency: payment.Currency,
            Amount: payment.Amount
        );
    }
}