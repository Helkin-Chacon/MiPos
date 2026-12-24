namespace MiPos.Domain.Entities.Sales;

public class SaleItem
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Guid SaleId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? OrderItemId { get; set; }
    public int LineNumber { get; set; }
    public bool IsTakeaway { get; set; }
    public string? Barcode { get; set; }
    public required string ItemName { get; set; }
    public required string UnitOfMeasureCode { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineSubtotal { get; set; }
    public decimal LineTotal { get; set; }
    public string? ComboComponentsSnapshot { get; set; }
}
