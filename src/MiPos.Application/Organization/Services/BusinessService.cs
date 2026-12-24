using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiPos.Application.Catalog.Interfaces;
using MiPos.Application.Catalog.Requests;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Identity.Interfaces;
using MiPos.Application.Organization.Interfaces;
using MiPos.Application.Organization.Requests;
using MiPos.Application.Organization.Responses;
using MiPos.Domain.Constants.Catalog;
using MiPos.Domain.Entities.Identity;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Entities.Payments;
using MiPos.Domain.Enums.Typologies;

namespace MiPos.Application.Organization.Services;

public class BusinessService(IMiPosDbContext dbContext,
    IPasswordHasher<User> passwordHasher, IBranchService branchService, IRoleService roleService, ICategoryService categoryService) : IBusinessService
{
    public async Task<BusinessResponse> GetBusinessByIdAsync(Guid businessId, CancellationToken cancellationToken)
    {
        var business = await dbContext.Businesses.AsNoTracking()
            .SingleOrDefaultAsync(business => business.Id == businessId && business.DeletedAt == null, cancellationToken)
            ?? throw new NotFoundException("Negocio no encontrado", "No existe un negocio con ese identificador.");

        return ToResponse(business);
    }

    public async Task<CreateBusinessResponse> CreateBusinessAsync(CreateBusinessRequest request, CancellationToken cancellationToken)
    {
        if (request.Branches is not { Count: > 0 } || request.Branches.Any(branch => branch is null))
        {
            throw new BusinessValidationException("Sedes requeridas", "Incluye al menos una sede y completa los datos de cada sede.");
        }

        await using var transaction = await dbContext.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        var now = DateTime.UtcNow;
        var business = new Business
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            LogoPath = request.LogoPath,
            Email = request.Email,
            LegalName = request.LegalName,
            TaxIdentification = request.TaxIdentification,
            InventoryMode = request.InventoryMode,
            PriceMode = request.PriceMode,
            CountryCode = "CO",
            CurrencyCode = "COP",
            TimeZone = "America/Bogota",
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Businesses.Add(business);
        foreach (var paymentMethodId in new[] { PaymentMethod.CashId, PaymentMethod.BankTransferId })
        {
            dbContext.BusinessPaymentMethods.Add(new BusinessPaymentMethod
            {
                Id = Guid.NewGuid(),
                BusinessId = business.Id,
                PaymentMethodId = paymentMethodId,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var typologies = dbContext.Typologies.AsNoTracking();
        var location = await (
            from department in typologies
            from municipality in typologies
            where department.GroupId == (int)TypologyGroup.Department && department.Code == "85"
                && municipality.GroupId == (int)TypologyGroup.Municipality && municipality.Code == "85001"
            select new { DepartmentId = department.Id, MunicipalityId = municipality.Id })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new BusinessValidationException("Ubicación inicial no disponible",
                "El catálogo debe incluir el departamento de Casanare y el municipio de Yopal.");

        var branchIds = new List<Guid>(request.Branches.Count);
        foreach (var branchRequest in request.Branches)
        {
            var branch = await branchService.CreateBranchAsync(business.Id, new CreateBranchRequest
            {
                Name = branchRequest.Name,
                DepartmentId = location.DepartmentId,
                MunicipalityId = location.MunicipalityId,
                Address = branchRequest.Address,
                Phone = branchRequest.Phone,
                OperationModeId = branchRequest.OperationModeId,
                UsesTables = branchRequest.UsesTables,
                TableCount = branchRequest.TableCount,
                TimeZone = business.TimeZone,
                IsActive = true
            }, cancellationToken);
            branchIds.Add(branch.Id);
        }

        var normalizedUsername = User.NormalizeUsername(request.Administrator.Username);
        if (await dbContext.Users.AnyAsync(user => user.NormalizedUsername == normalizedUsername, cancellationToken))
        {
            throw new ConflictException("Usuario duplicado", "Ese nombre de usuario ya está en uso.");
        }

        var superAdminRole = await roleService.AddDefaultRolesAsync(business, cancellationToken);

        var administrator = new User
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            RoleId = superAdminRole.Id,
            Username = request.Administrator.Username.Trim(),
            NormalizedUsername = normalizedUsername,
            FirstName = request.Administrator.FirstName.Trim(),
            LastName = request.Administrator.LastName.Trim(),
            Email = request.Administrator.Email.Trim(),
            PasswordHash = string.Empty,
            CreatedAt = now,
            UpdatedAt = now
        };
        administrator.PasswordHash = passwordHasher.HashPassword(administrator, request.Administrator.Password);
        dbContext.Users.Add(administrator);
        await dbContext.SaveChangesAsync(cancellationToken);
        await categoryService.CreateCategoryAsync(business.Id, new CreateCategoryRequest
        {
            Code = CategoryCodes.Combos,
            Name = "Combos"
        }, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return new CreateBusinessResponse
        {
            InventoryMode = business.InventoryMode,
            PriceMode = business.PriceMode,
            BusinessId = business.Id,
            BranchId = branchIds[0],
            BranchIds = branchIds,
            AdministratorId = administrator.Id
        };
    }

    public async Task<BusinessResponse> UpdateBusinessAsync(Guid businessId, UpdateBusinessRequest request, CancellationToken cancellationToken)
    {
        var business = await dbContext.Businesses
            .SingleOrDefaultAsync(business => business.Id == businessId && business.DeletedAt == null, cancellationToken)
            ?? throw new NotFoundException("Negocio no encontrado", "No existe un negocio con ese identificador.");

        business.Name = request.Name;
        business.LegalName = request.LegalName;
        business.TaxIdentification = request.TaxIdentification;
        business.LogoPath = request.LogoPath;
        business.Email = request.Email;
        business.InventoryMode = request.InventoryMode ?? business.InventoryMode;
        business.PriceMode = request.PriceMode ?? business.PriceMode;
        business.IsActive = request.IsActive;
        business.UpdatedAt = DateTime.UtcNow;
        business.Version++;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(business);
    }

    private static BusinessResponse ToResponse(Business business)
    {
        return new BusinessResponse
        {
            Id = business.Id,
            Name = business.Name,
            LogoPath = business.LogoPath,
            Email = business.Email,
            LegalName = business.LegalName,
            TaxIdentification = business.TaxIdentification,
            InventoryMode = business.InventoryMode,
            PriceMode = business.PriceMode,
            CountryCode = business.CountryCode,
            CurrencyCode = business.CurrencyCode,
            TimeZone = business.TimeZone,
            IsActive = business.IsActive,
            CreatedAt = business.CreatedAt,
            UpdatedAt = business.UpdatedAt,
            Version = business.Version
        };
    }
}
