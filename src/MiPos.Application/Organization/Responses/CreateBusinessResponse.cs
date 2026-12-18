using MiPos.Domain.Enums.Organization;

namespace MiPos.Application.Organization.Responses;

public class CreateBusinessResponse
{
    public InventoryMode InventoryMode { get; set; }
    public PriceMode PriceMode { get; set; }

    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
    public List<Guid> BranchIds { get; set; } = [];
    public Guid AdministratorId { get; set; }
}
