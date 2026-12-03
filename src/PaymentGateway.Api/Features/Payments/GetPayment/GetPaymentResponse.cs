using System.Text.Json.Serialization;

using PaymentGateway.Domain.Payments.Enums;

namespace PaymentGateway.Api.Features.Payments.GetPayment;

public class GetPaymentResponse
{
    public Guid Id { get; set; }
    public string MerchantReference { get; set; }
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public PaymentStatus Status { get; set; }
    public string CardNumberLastFour { get; set; }
    public int ExpiryMonth { get; set; }
    public int ExpiryYear { get; set; }
    public string Currency { get; set; }
    public int Amount { get; set; }
}