namespace MiPos.Domain.Entities.Payments;

public class BusinessPaymentMethod
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid PaymentMethodId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public long Version { get; set; } = 1;
}
