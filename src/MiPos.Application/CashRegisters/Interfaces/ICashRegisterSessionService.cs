using MiPos.Application.CashRegisters.Requests;
using MiPos.Application.CashRegisters.Responses;

namespace MiPos.Application.CashRegisters.Interfaces;

public interface ICashRegisterSessionService
{
    Task<CashRegisterSessionResponse?> GetCurrentCashRegisterSessionAsync(Guid businessId, Guid branchId,
        CancellationToken cancellationToken);

    Task<Guid?> GetCurrentCashRegisterSessionIdAsync(Guid businessId, Guid branchId, CancellationToken cancellationToken);

    Task<CashRegisterSessionResponse> OpenCashRegisterSessionAsync(Guid businessId, Guid branchId,
        OpenCashRegisterSessionRequest request, CancellationToken cancellationToken);

    Task<CashRegisterSessionResponse> CloseCashRegisterSessionAsync(Guid businessId, Guid branchId,
        Guid sessionId, CloseCashRegisterSessionRequest request, CancellationToken cancellationToken);

    Task LockOpenSessionAsync(Guid businessId, Guid branchId, Guid sessionId, CancellationToken cancellationToken);

    Task<List<CashRegisterMovementResponse>> GetCashRegisterMovementsAsync(Guid businessId, Guid branchId,
        Guid sessionId, CancellationToken cancellationToken);

    Task<CashRegisterMovementResponse> CreateCashRegisterMovementAsync(Guid businessId, Guid branchId,
        Guid sessionId, CreateCashRegisterMovementRequest request, CancellationToken cancellationToken);
}
