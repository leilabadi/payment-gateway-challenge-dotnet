using FluentValidation;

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
    string Cvv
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
    ICurrentMerchant currentMerchant,
    IValidator<ProcessPaymentCommand> validator
)
    : IRequestHandler<ProcessPaymentCommand, Result<ProcessPaymentResult>>
{
    public async Task<Result<ProcessPaymentResult>> Handle(ProcessPaymentCommand request, CancellationToken cancellationToken)
    {
        FluentValidation.Results.ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            string errorMessage = string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage).Distinct());
            return Result<ProcessPaymentResult>.Failure(errorMessage, ErrorType.InvalidRequest);
        }

        Guid merchantId = currentMerchant.GetMerchantId();
        Guid paymentReference = Guid.NewGuid();

        IdempotencyRecordDto idempotencyRecordDto = new(request.IdempotencyKey, merchantId, paymentReference);

        (IdempotencyRecordDto record, bool isCreated) = await idempotencyRecordRepository
            .GetOrAddAsync(idempotencyRecordDto, cancellationToken);

        // Idempotency check - If the record is not created, it means a payment with the same idempotency key is already being processed or has been processed
        if (!isCreated)
        {
            PaymentDto? existingPaymentDto = await paymentRepository
                .GetByPaymentReferenceAsync(record.PaymentReference, merchantId, cancellationToken);

            return existingPaymentDto is null
                ? Result<ProcessPaymentResult>.Failure("A payment using this idempotency key is still being processed or has an unknown outcome.", ErrorType.Conflict)
                : Result<ProcessPaymentResult>.Success(CreateResult(request.IdempotencyKey, existingPaymentDto));
        }

        ProcessPaymentRequestDto acquirerRequest = CreateRequest(request);

        // Call the acquirer to process the payment. This should be implemented
        // using the Outbox pattern to ensure reliability and consistency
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
        return new ProcessPaymentRequestDto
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

        return new Payment(
            paymentReference: paymentReference,
            merchantId: merchantId,
            merchantReference: merchantId.ToString(),
            status: paymentStatus,
            cardNumberLastFour: request.CardNumber[^4..],
            expiryMonth: request.ExpiryMonth,
            expiryYear: request.ExpiryYear,
            currency: request.Currency,
            amount: request.Amount);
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