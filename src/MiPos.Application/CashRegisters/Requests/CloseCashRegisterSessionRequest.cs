using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MiPos.Application.CashRegisters.Requests;

public class CloseCashRegisterSessionRequest
{
    [JsonRequired]
    [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true)]
    public decimal CountedCash { get; set; }

    [JsonRequired]
    public int ClosingReasonId { get; set; }

    public string? Notes { get; set; }
}
