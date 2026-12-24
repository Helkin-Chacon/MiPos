using System.ComponentModel.DataAnnotations;

namespace MiPos.Application.CashRegisters.Requests;

public class CreateCashRegisterMovementRequest
{
    public int MovementTypeId { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999.99", ParseLimitsInInvariantCulture = true)]
    public decimal Amount { get; set; }

    [Required]
    public string Reason { get; set; } = string.Empty;
}
