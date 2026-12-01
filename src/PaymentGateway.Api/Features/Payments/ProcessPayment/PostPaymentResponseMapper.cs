using PaymentGateway.Api.Features.Payments.ProcessPayment;
using PaymentGateway.Application.Payments.GetPayment;
using PaymentGateway.Application.Payments.ProcessPayment;

using Riok.Mapperly.Abstractions;

namespace PaymentGateway.Api.Mapings;

[Mapper]
public partial class PostPaymentResponseMapper
{
    [MapProperty(nameof(GetPaymentResult.PaymentReference), nameof(PostPaymentResponse.Id))]
    public partial PostPaymentResponse ToContract(ProcessPaymentResult result);
}
