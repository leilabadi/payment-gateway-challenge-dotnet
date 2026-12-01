using PaymentGateway.Application.Payments.Abstractions;

namespace PaymentGateway.Infrastructure.Persistence.Payments;

public class PaymentRepository(PaymentPersistenceMapper mapper) : IPaymentRepository
{
    private readonly object _lockObject = new();
    private readonly List<Payment> _payments = [];

    public Task<PaymentDto> AddAsync(PaymentDto paymentDto, CancellationToken cancellationToken)
    {
        lock (_lockObject)
        {
            Payment payment = mapper.ToEntity(paymentDto);

            payment.Id = _payments.Count + 1; // Simulate auto-incrementing ID
            _payments.Add(payment);

            return Task.FromResult(mapper.ToDto(payment));
        }
    }

    public Task<PaymentDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        lock (_lockObject)
        {
            Payment? payment = _payments.FirstOrDefault(p => p.Id == id);
            return Task.FromResult(payment is not null ? mapper.ToDto(payment) : null);
        }
    }

    public Task<PaymentDto?> GetByPaymentReferenceAsync(Guid paymentReference, Guid merchantId, CancellationToken cancellationToken)
    {
        lock (_lockObject)
        {
            Payment? payment = _payments
                .FirstOrDefault(p => p.PaymentReference == paymentReference && p.MerchantId == merchantId);

            return Task.FromResult(payment is not null ? mapper.ToDto(payment) : null);
        }
    }
}
