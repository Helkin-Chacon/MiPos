using System.ComponentModel.DataAnnotations;

namespace MiPos.Application.Payments.Requests;

public class PayOrderRequest
{
    public string? PaymentMethodCode { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999.99", ParseLimitsInInvariantCulture = true)]
    public decimal? AmountReceived { get; set; }
}
