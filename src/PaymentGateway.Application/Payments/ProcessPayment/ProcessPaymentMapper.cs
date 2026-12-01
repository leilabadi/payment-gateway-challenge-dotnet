using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Application.Payments.ProcessPayment;
using PaymentGateway.Domain.Payments.Entities;

using Riok.Mapperly.Abstractions;

namespace PaymentGateway.Application.Payments.GetPayment;

[Mapper]
public partial class ProcessPaymentMapper
{
    [MapperIgnoreTarget(nameof(PaymentDto.Id))]
    public partial PaymentDto ToDto(Payment response);
}
