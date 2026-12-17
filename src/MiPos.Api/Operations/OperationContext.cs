namespace MiPos.Api.Operations;

public class OperationContext(IHttpContextAccessor accessor)
{
    internal const string BusinessHeader = "X-Business-Id";
    internal const string BranchHeader = "X-Branch-Id";

    private readonly Lazy<Guid?> businessId = new(() => ReadId(accessor, BusinessHeader));
    private readonly Lazy<Guid?> branchId = new(() => ReadId(accessor, BranchHeader));

    public Guid? BusinessId => businessId.Value;
    public Guid? BranchId => branchId.Value;

    public Guid RequireBusinessId() =>
        BusinessId ?? throw new BadHttpRequestException($"Envía el encabezado {BusinessHeader}.");

    public Guid RequireBranchId() =>
        BranchId ?? throw new BadHttpRequestException($"Envía el encabezado {BranchHeader}.");

    private static Guid? ReadId(IHttpContextAccessor accessor, string name)
    {
        var context = accessor.HttpContext
            ?? throw new InvalidOperationException("No HTTP request is available.");

        if (!context.Request.Headers.TryGetValue(name, out var value) ||
            (value.Count == 1 && string.IsNullOrWhiteSpace(value[0])))
        {
            return null;
        }

        if (value.Count != 1 || !Guid.TryParse(value[0], out var id) || id == Guid.Empty)
        {
            throw new BadHttpRequestException($"El encabezado {name} debe contener un UUID válido.");
        }

        return id;
    }
}
