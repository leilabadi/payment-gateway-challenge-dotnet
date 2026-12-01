using PaymentGateway.Application.Payments.Abstractions;

using Riok.Mapperly.Abstractions;

namespace PaymentGateway.Application.Payments.GetPayment;

[Mapper]
public partial class GetPaymentMapper
{
    [MapperIgnoreSource(nameof(PaymentDto.Id))]
    public partial GetPaymentResult ToResult(PaymentDto response);
}
