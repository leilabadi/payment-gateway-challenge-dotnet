namespace PaymentGateway.Domain.Payments.Enums;

public enum PaymentStatus
{
    /// <summary>
    /// Payment is authorized
    /// </summary>
    Authorized,
    /// <summary>
    /// Payment is declined
    /// </summary>
    Declined,
    /// <summary>
    /// Request is rejected
    /// </summary>
    Rejected,
}