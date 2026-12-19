using Microsoft.EntityFrameworkCore;
using MiPos.Application.CashRegisters.Interfaces;
using MiPos.Application.CashRegisters.Requests;
using MiPos.Application.CashRegisters.Responses;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Identity.Interfaces;
using MiPos.Application.Identity.Responses;
using MiPos.Application.Organization.Interfaces;
using MiPos.Domain.Entities.CashRegisters;
using MiPos.Domain.Enums.Typologies;

namespace MiPos.Application.CashRegisters.Services;

public class CashRegisterSessionService(IMiPosDbContext dbContext, IProfileService profiles, IBranchService branches)
    : ICashRegisterSessionService
{
    public async Task<CashRegisterSessionResponse?> GetCurrentCashRegisterSessionAsync(Guid businessId, Guid branchId,
        CancellationToken cancellationToken)
    {
        await GetOperatorAsync(businessId, branchId, cancellationToken);
        return await ReadCurrentSessionAsync(businessId, branchId, cancellationToken);
    }

    public async Task<CashRegisterSessionResponse> OpenCashRegisterSessionAsync(Guid businessId, Guid branchId,
        OpenCashRegisterSessionRequest request, CancellationToken cancellationToken)
    {
        var profile = await GetOperatorAsync(businessId, branchId, cancellationToken);
        if (decimal.Round(request.OpeningAmount, 2) != request.OpeningAmount)
        {
            throw new BusinessValidationException("Base inicial inválida", "La base inicial admite hasta dos decimales.");
        }

        var now = DateTime.UtcNow;
        var register = await MainRegister(businessId, branchId).SingleOrDefaultAsync(cancellationToken);
        if (register is null)
        {
            register = CashRegister.CreateMain(businessId, branchId, now);
            dbContext.CashRegisters.Add(register);
        }
        else
        {
            if (!register.IsActive || register.DeletedAt is not null)
            {
                throw new ConflictException("Caja inactiva", "La caja principal de la sede no está disponible.");
            }

            if (await OpenSessions(businessId).AnyAsync(session => session.CashRegisterId == register.Id, cancellationToken))
            {
                throw new ConflictException("Caja ya abierta", "La caja principal ya tiene un turno abierto.");
            }
        }

        var session = new CashRegisterSession
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            CashRegisterId = register.Id,
            OpenedByUserId = profile.Id,
            ResponsibleUserId = profile.Id,
            Status = CashRegisterSession.OpenStatus,
            OpeningAmount = request.OpeningAmount,
            OpenedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.CashRegisterSessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(session, register, profile.FirstName, profile.LastName);
    }

    public async Task<List<CashRegisterMovementResponse>> GetCashRegisterMovementsAsync(Guid businessId, Guid branchId,
        Guid sessionId, CancellationToken cancellationToken)
    {
        await GetOperatorAsync(businessId, branchId, cancellationToken);
        await FindSessionAsync(businessId, branchId, sessionId, cancellationToken);
        var movements = await dbContext.CashRegisterMovements.AsNoTracking()
            .Where(movement => movement.BusinessId == businessId && movement.CashRegisterSessionId == sessionId)
            .OrderByDescending(movement => movement.OperationAt).ThenBy(movement => movement.Id)
            .ToListAsync(cancellationToken);

        return movements.ConvertAll(ToMovementResponse);
    }

    public async Task<CashRegisterMovementResponse> CreateCashRegisterMovementAsync(Guid businessId, Guid branchId,
        Guid sessionId, CreateCashRegisterMovementRequest request, CancellationToken cancellationToken)
    {
        var profile = await GetOperatorAsync(businessId, branchId, cancellationToken);
        var session = await FindSessionAsync(businessId, branchId, sessionId, cancellationToken);
        if (session.Status != CashRegisterSession.OpenStatus)
        {
            throw new ConflictException("Turno cerrado", "Solo puedes registrar movimientos en un turno abierto.");
        }

        if ((CashRegisterMovementType)request.MovementTypeId is not
            (CashRegisterMovementType.ManualIncome or CashRegisterMovementType.Withdrawal))
        {
            throw new BusinessValidationException("Tipo de movimiento inválido", "Selecciona un ingreso o una salida.");
        }

        if (decimal.Round(request.Amount, 2) != request.Amount)
        {
            throw new BusinessValidationException("Importe inválido", "El importe admite hasta dos decimales.");
        }

        var now = DateTime.UtcNow;
        var movement = new CashRegisterMovement
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            CashRegisterSessionId = sessionId,
            UserId = profile.Id,
            MovementTypeId = request.MovementTypeId,
            Amount = request.Amount,
            Reason = request.Reason.Trim(),
            OperationAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.CashRegisterMovements.Add(movement);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToMovementResponse(movement);
    }

    private async Task<CashRegisterSession> FindSessionAsync(Guid businessId, Guid branchId, Guid sessionId,
        CancellationToken cancellationToken) =>
        await dbContext.CashRegisterSessions.AsNoTracking().SingleOrDefaultAsync(session =>
            session.Id == sessionId && session.BusinessId == businessId &&
            dbContext.CashRegisters.Any(register => register.Id == session.CashRegisterId &&
                register.BusinessId == businessId && register.BranchId == branchId), cancellationToken)
        ?? throw new NotFoundException("Turno no encontrado", "No existe un turno con ese identificador en la sede.");

    private static CashRegisterMovementResponse ToMovementResponse(CashRegisterMovement movement) => new()
    {
        Id = movement.Id,
        CashRegisterSessionId = movement.CashRegisterSessionId,
        UserId = movement.UserId,
        MovementTypeId = movement.MovementTypeId,
        Amount = movement.Amount,
        Reason = movement.Reason,
        Status = movement.Status,
        OperationAt = movement.OperationAt
    };

    private async Task<UserProfileResponse> GetOperatorAsync(Guid businessId, Guid branchId, CancellationToken cancellationToken)
    {
        var profile = await profiles.GetCurrentUserAsync(cancellationToken);
        if (profile.BusinessId != businessId || !profile.Branches.Any(branch => branch.Id == branchId))
        {
            throw new NotFoundException("Sede no encontrada", "No existe una sede disponible con ese identificador.");
        }

        await branches.FindBranchAsync(businessId, branchId, cancellationToken);
        return profile;
    }

    private async Task<CashRegisterSessionResponse?> ReadCurrentSessionAsync(Guid businessId, Guid branchId,
        CancellationToken cancellationToken)
    {
        var current = await (
            from session in OpenSessions(businessId).AsNoTracking()
            join register in MainRegister(businessId, branchId).AsNoTracking()
                on new { Id = session.CashRegisterId, session.BusinessId } equals new { register.Id, register.BusinessId }
            join responsible in dbContext.Users.AsNoTracking()
                on new { Id = session.ResponsibleUserId, session.BusinessId } equals new { responsible.Id, responsible.BusinessId }
            select new { Session = session, Register = register, responsible.FirstName, responsible.LastName })
            .SingleOrDefaultAsync(cancellationToken);

        return current is null ? null : ToResponse(current.Session, current.Register, current.FirstName, current.LastName);
    }

    private IQueryable<CashRegister> MainRegister(Guid businessId, Guid branchId) =>
        dbContext.CashRegisters.Where(register => register.BusinessId == businessId && register.BranchId == branchId &&
            register.Code == CashRegister.MainCode);

    private IQueryable<CashRegisterSession> OpenSessions(Guid businessId) =>
        dbContext.CashRegisterSessions.Where(session => session.BusinessId == businessId &&
            session.Status == CashRegisterSession.OpenStatus);

    private static CashRegisterSessionResponse ToResponse(CashRegisterSession session, CashRegister register,
        string firstName, string? lastName) => new()
    {
        Id = session.Id,
        BusinessId = session.BusinessId,
        BranchId = register.BranchId,
        CashRegisterId = register.Id,
        CashRegisterName = register.Name,
        OpenedByUserId = session.OpenedByUserId,
        ResponsibleUserId = session.ResponsibleUserId,
        ResponsibleUserName = $"{firstName} {lastName}".Trim(),
        Status = session.Status,
        OpeningAmount = session.OpeningAmount,
        OpenedAt = session.OpenedAt,
        Version = session.Version
    };
}
