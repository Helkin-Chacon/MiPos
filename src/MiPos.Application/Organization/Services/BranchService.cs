using Microsoft.EntityFrameworkCore;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Organization.Interfaces;
using MiPos.Application.Organization.Requests;
using MiPos.Application.Organization.Responses;
using MiPos.Domain.Entities.CashRegisters;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Entities.RestaurantTables;
using MiPos.Domain.Enums.Typologies;

namespace MiPos.Application.Organization.Services;

public class BranchService(IMiPosDbContext dbContext) : IBranchService
{
    public async Task<List<BranchResponse>> GetBranchesByBusinessIdAsync(
        Guid businessId, Guid? branchId, bool includeOpenCashRegisterSessions, CancellationToken cancellationToken)
    {
        await GetBusinessAsync(businessId, cancellationToken);

        var branches = await dbContext.Branches.AsNoTracking().Include(branch => branch.Business)
            .Where(branch => branch.BusinessId == businessId && branch.DeletedAt == null &&
                branch.Business.DeletedAt == null &&
                (!branchId.HasValue || (branch.Id == branchId && branch.IsActive)))
            .OrderBy(branch => branch.Name)
            .ThenBy(branch => branch.Id)
            .ToListAsync(cancellationToken);

        var response = branches.ConvertAll(ToResponse);
        if (!includeOpenCashRegisterSessions || response.Count == 0)
        {
            return response;
        }

        var activeBranchIds = branches.Where(branch => branch.IsActive && branch.Business.IsActive)
            .Select(branch => branch.Id).ToArray();
        var openSessions = await (
            from register in dbContext.CashRegisters.AsNoTracking()
            join session in dbContext.CashRegisterSessions.AsNoTracking()
                on new { CashRegisterId = register.Id, register.BusinessId } equals new { session.CashRegisterId, session.BusinessId }
            join responsible in dbContext.Users.AsNoTracking()
                on new { Id = session.ResponsibleUserId, session.BusinessId } equals new { responsible.Id, responsible.BusinessId }
            where register.BusinessId == businessId && activeBranchIds.Contains(register.BranchId) &&
                register.Code == CashRegister.MainCode && register.IsActive && register.DeletedAt == null &&
                session.Status == CashRegisterSession.OpenStatus
            select new
            {
                register.BranchId,
                Session = new OpenBranchCashRegisterSessionResponse
                {
                    Id = session.Id,
                    OpenedAt = session.OpenedAt,
                    ResponsibleUserId = responsible.Id,
                    ResponsibleUserName = (responsible.FirstName + " " + (responsible.LastName ?? "")).Trim()
                }
            }).ToDictionaryAsync(item => item.BranchId, item => item.Session, cancellationToken);

        foreach (var branch in response)
        {
            branch.OpenCashRegisterSession = openSessions.GetValueOrDefault(branch.Id);
        }

        return response;
    }

    public async Task<BranchResponse> GetBranchByIdAsync(Guid businessId, Guid branchId, CancellationToken cancellationToken)
    {
        var branch = await FindBranchAsync(dbContext.Branches.AsNoTracking().Include(branch => branch.Business),
            businessId, branchId, allowInactive: true, cancellationToken);

        return ToResponse(branch);
    }

    public async Task<BranchResponse> CreateBranchAsync(
        Guid businessId, CreateBranchRequest request, CancellationToken cancellationToken)
    {
        if (request.TableCount < 0 || request.TableCount > RestaurantTable.MaximumBatchSize)
        {
            throw new BusinessValidationException("Cantidad de mesas inválida",
                $"Ingresa una cantidad entre 0 y {RestaurantTable.MaximumBatchSize}.");
        }

        if (!request.UsesTables && request.TableCount > 0)
        {
            throw new BusinessValidationException("Manejo de mesas desactivado",
                "Activa el manejo de mesas para crear mesas en la sede.");
        }

        var business = await GetBusinessAsync(businessId, cancellationToken);
        if (!business.IsActive)
        {
            throw new ConflictException("Negocio inactivo", "Activa el negocio antes de crear un establecimiento.");
        }

        var operationModeId = await GetOperationModeIdAsync(request.OperationModeId, cancellationToken);
        await ValidateLocationAsync(request.DepartmentId, request.MunicipalityId, cancellationToken);
        var timeZone = GetTimeZone(request.TimeZone);
        var now = DateTime.UtcNow;
        var branch = new Branch
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            Name = request.Name,
            DepartmentId = request.DepartmentId,
            MunicipalityId = request.MunicipalityId,
            Address = request.Address,
            Phone = request.Phone,
            OperationModeId = operationModeId,
            UsesTables = request.UsesTables,
            TimeZone = timeZone,
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Branches.Add(branch);
        dbContext.CashRegisters.Add(CashRegister.CreateMain(businessId, branch.Id, now));
        for (var number = 1; number <= request.TableCount; number++)
        {
            dbContext.RestaurantTables.Add(RestaurantTable.CreateNumbered(businessId, branch.Id, number, number, now));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(branch, business.TimeZone);
    }

    public async Task<BranchResponse> UpdateBranchAsync(
        Guid businessId, Guid branchId, UpdateBranchRequest request, CancellationToken cancellationToken)
    {
        var branch = await FindBranchAsync(dbContext.Branches.Include(branch => branch.Business),
            businessId, branchId, allowInactive: true, cancellationToken);

        await ValidateLocationAsync(request.DepartmentId, request.MunicipalityId, cancellationToken);
        var operationModeId = await GetOperationModeIdAsync(request.OperationModeId, cancellationToken);
        var timeZone = GetTimeZone(request.TimeZone);
        branch.Name = request.Name;
        branch.Address = request.Address;
        branch.Phone = request.Phone;
        branch.OperationModeId = operationModeId;
        branch.UsesTables = request.UsesTables;
        branch.DepartmentId = request.DepartmentId;
        branch.MunicipalityId = request.MunicipalityId;
        branch.TimeZone = timeZone;
        branch.IsActive = request.IsActive;
        branch.UpdatedAt = DateTime.UtcNow;
        branch.Version++;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(branch);
    }

    public async Task<PosSettingsResponse> GetPosSettingsAsync(
        Guid businessId, Guid branchId, CancellationToken cancellationToken)
    {
        var branch = await FindBranchAsync(businessId, branchId, cancellationToken);
        return ToPosSettingsResponse(branch);
    }

    public async Task<PosSettingsResponse> UpdatePosSettingsAsync(
        Guid businessId, Guid branchId, UpdatePosSettingsRequest request, CancellationToken cancellationToken)
    {
        var branch = await FindBranchAsync(dbContext.Branches, businessId, branchId,
            allowInactive: false, cancellationToken);
        if (branch.Version != request.Version)
        {
            throw new ConflictException("Configuración actualizada", "Vuelve a cargar la configuración del POS antes de guardar.");
        }

        if (HasFractionBeyondCents(request.PackagingChargeAmount) || HasFractionBeyondCents(request.DefaultDeliveryFee))
        {
            throw new BusinessValidationException("Valor inválido", "Los valores del POS admiten hasta dos decimales.");
        }

        branch.DineInEnabled = request.DineInEnabled;
        branch.UsesTables = request.UsesTables;
        branch.TakeawayEnabled = request.TakeawayEnabled;
        branch.DeliveryEnabled = request.DeliveryEnabled;
        branch.PackagingChargeEnabled = request.PackagingChargeEnabled;
        branch.PackagingChargeAmount = request.PackagingChargeAmount;
        branch.PackagingChargeMode = request.PackagingChargeMode;
        branch.DefaultDeliveryFee = request.DefaultDeliveryFee;
        branch.AllowDeliveryFeeOverride = request.AllowDeliveryFeeOverride;
        branch.UpdatedAt = DateTime.UtcNow;
        branch.Version++;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToPosSettingsResponse(branch);
    }

    private static bool HasFractionBeyondCents(decimal? amount) =>
        amount is decimal value && decimal.Round(value, 2) != value;

    public Task<Branch> FindBranchAsync(Guid businessId, Guid branchId, CancellationToken cancellationToken,
        bool allowInactive = false) =>
        FindBranchAsync(dbContext.Branches.AsNoTracking(), businessId, branchId, allowInactive, cancellationToken);

    private static async Task<Branch> FindBranchAsync(
        IQueryable<Branch> branches, Guid businessId, Guid branchId, bool allowInactive,
        CancellationToken cancellationToken) =>
        await branches.SingleOrDefaultAsync(branch => branch.Id == branchId &&
            branch.BusinessId == businessId && branch.DeletedAt == null && branch.Business.DeletedAt == null &&
            (allowInactive || (branch.IsActive && branch.Business.IsActive)), cancellationToken)
        ?? throw new NotFoundException("Establecimiento no encontrado", "No existe un establecimiento disponible con ese identificador.");

    private static PosSettingsResponse ToPosSettingsResponse(Branch branch) => new()
    {
        BranchId = branch.Id,
        DineInEnabled = branch.DineInEnabled,
        UsesTables = branch.UsesTables,
        TakeawayEnabled = branch.TakeawayEnabled,
        DeliveryEnabled = branch.DeliveryEnabled,
        PackagingChargeEnabled = branch.PackagingChargeEnabled,
        PackagingChargeAmount = branch.PackagingChargeAmount,
        PackagingChargeMode = branch.PackagingChargeMode,
        DefaultDeliveryFee = branch.DefaultDeliveryFee,
        AllowDeliveryFeeOverride = branch.AllowDeliveryFeeOverride,
        Version = branch.Version
    };

    private async Task ValidateLocationAsync(int? departmentId, int? municipalityId, CancellationToken cancellationToken)
    {
        if (municipalityId.HasValue && !departmentId.HasValue)
        {
            throw new BusinessValidationException("Departamento requerido", "Selecciona el departamento del municipio.");
        }

        if (departmentId is int department && !await dbContext.Typologies.AnyAsync(typology =>
                typology.Id == department && typology.GroupId == (int)TypologyGroup.Department && typology.IsActive,
                cancellationToken))
        {
            throw new BusinessValidationException("Departamento inválido", "Selecciona un departamento activo.");
        }

        if (municipalityId is int municipality && !await dbContext.Typologies.AnyAsync(typology =>
                typology.Id == municipality && typology.GroupId == (int)TypologyGroup.Municipality &&
                typology.IsActive && typology.ParentId == departmentId, cancellationToken))
        {
            throw new BusinessValidationException("Municipio inválido", "Selecciona un municipio activo del departamento.");
        }
    }

    private async Task<Business> GetBusinessAsync(Guid businessId, CancellationToken cancellationToken)
    {
        return await dbContext.Businesses.AsNoTracking()
            .SingleOrDefaultAsync(business => business.Id == businessId && business.DeletedAt == null, cancellationToken)
            ?? throw new NotFoundException("Negocio no encontrado", "No existe un negocio con ese identificador.");
    }

    private async Task<int> GetOperationModeIdAsync(int? requestedId, CancellationToken cancellationToken)
    {
        var id = requestedId ?? (int)OperationMode.CashRegisterOnly;
        var isValid = await dbContext.Typologies.AsNoTracking().AnyAsync(
            typology => typology.Id == id && typology.GroupId == (int)TypologyGroup.OperationMode && typology.IsActive,
            cancellationToken);

        if (!isValid)
        {
            throw new BusinessValidationException("Modalidad de operación inválida",
                "Selecciona una modalidad de operación activa.");
        }

        return id;
    }

    private static string? GetTimeZone(string? timeZone)
    {
        if (string.IsNullOrWhiteSpace(timeZone))
        {
            return null;
        }

        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out _))
        {
            throw new BusinessValidationException("Zona horaria inválida",
                "Indica una zona horaria válida o deja el campo vacío para usar la del negocio.");
        }

        return timeZone;
    }

    private static BranchResponse ToResponse(Branch branch) => ToResponse(branch, branch.Business.TimeZone);

    private static BranchResponse ToResponse(Branch branch, string businessTimeZone)
    {
        return new BranchResponse
        {
            Id = branch.Id,
            BusinessId = branch.BusinessId,
            Name = branch.Name,
            DepartmentId = branch.DepartmentId,
            MunicipalityId = branch.MunicipalityId,
            Address = branch.Address,
            Phone = branch.Phone,
            OperationModeId = branch.OperationModeId,
            UsesTables = branch.UsesTables,
            TimeZone = string.IsNullOrWhiteSpace(branch.TimeZone) ? businessTimeZone : branch.TimeZone,
            IsActive = branch.IsActive,
            CreatedAt = branch.CreatedAt,
            UpdatedAt = branch.UpdatedAt,
            Version = branch.Version
        };
    }
}
