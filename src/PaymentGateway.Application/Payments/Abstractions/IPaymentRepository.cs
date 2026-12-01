namespace PaymentGateway.Application.Payments.Abstractions;

public interface IPaymentRepository
{
    Task<PaymentDto> AddAsync(PaymentDto paymentDto, CancellationToken cancellationToken);
    Task<PaymentDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<PaymentDto?> GetByPaymentReferenceAsync(Guid paymentReference, Guid merchantId, CancellationToken cancellationToken);
}
