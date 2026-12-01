using PaymentGateway.Application.Payments.Abstractions;

namespace PaymentGateway.Infrastructure.Persistence.Payments;

public class PaymentRepository(PaymentPersistenceMapper mapper) : IPaymentRepository
{
    private readonly List<Payment> _payments = [];

    public Task<PaymentDto> AddAsync(PaymentDto paymentDto, CancellationToken cancellationToken)
    {
        Payment payment = mapper.ToEntity(paymentDto);

        payment.Id = _payments.Count + 1; // Simulate auto-incrementing ID
        _payments.Add(payment);

        return Task.FromResult(mapper.ToDto(payment));
    }

    public Task<PaymentDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        Payment? payment = _payments.FirstOrDefault(p => p.Id == id);

        PaymentDto? dto = payment is not null
            ? mapper.ToDto(payment)
            : null;

        return Task.FromResult(dto);
    }

    public Task<PaymentDto?> GetByPaymentReferenceAsync(Guid paymentReference, CancellationToken cancellationToken)
    {
        Payment? payment = _payments.FirstOrDefault(p => p.PaymentReference == paymentReference);

        PaymentDto? dto = payment is not null
            ? mapper.ToDto(payment)
            : null;

        return Task.FromResult(dto);
    }
}
