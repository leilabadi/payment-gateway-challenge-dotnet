using MediatR;

using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Domain.Payments.Enums;

namespace PaymentGateway.Application.Payments.GetPayment;

public record GetPaymentQuery(Guid PaymentReference) : IRequest<GetPaymentResult?>;

public record GetPaymentResult
(
    Guid PaymentReference,
    Guid MerchantId,
    string MerchantReference,
    PaymentStatus Status,
    string CardNumberLastFour,
    int ExpiryMonth,
    int ExpiryYear,
    string Currency,
    int Amount
);

public class GetPaymentQueryHandler
(
    IPaymentRepository repository,
    GetPaymentMapper getPaymentMapper
) : IRequestHandler<GetPaymentQuery, GetPaymentResult?>
{
    public async Task<GetPaymentResult?> Handle(GetPaymentQuery request, CancellationToken cancellationToken)
    {
        PaymentDto? paymentDto = await repository.GetByPaymentReferenceAsync(request.PaymentReference, cancellationToken);

        return paymentDto != null
            ? getPaymentMapper.ToResult(paymentDto)
            : null;
    }
}
