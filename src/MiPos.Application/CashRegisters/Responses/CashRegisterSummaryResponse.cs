namespace MiPos.Application.CashRegisters.Responses;

public class CashRegisterSummaryResponse
{
    public decimal TotalSold { get; set; }
    public decimal CashSales { get; set; }
    public decimal TransferSales { get; set; }
    public decimal ManualIncome { get; set; }
    public decimal ManualWithdrawals { get; set; }
    public decimal ExpectedCash { get; set; }
}
