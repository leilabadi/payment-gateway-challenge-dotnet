using PaymentGateway.Application.Payments.Abstractions;

using Riok.Mapperly.Abstractions;

namespace PaymentGateway.Infrastructure.Persistence.Payments;

[Mapper]
public partial class PaymentPersistenceMapper
{
    [MapperIgnoreSource(nameof(Payment.CreatedAt))]
    [MapperIgnoreSource(nameof(Payment.UpdatedAt))]
    public partial PaymentDto ToDto(Payment response);

    [MapperIgnoreTarget(nameof(Payment.CreatedAt))]
    [MapperIgnoreTarget(nameof(Payment.UpdatedAt))]
    public partial Payment ToEntity(PaymentDto payment);
}
