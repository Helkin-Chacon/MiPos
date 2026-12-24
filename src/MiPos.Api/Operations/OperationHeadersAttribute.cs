namespace MiPos.Api.Operations;

public enum BranchHeader
{
    Omitted,
    Optional,
    Required
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class OperationHeadersAttribute(BranchHeader branch = BranchHeader.Omitted, bool requiresDeviceDateTime = false) : Attribute
{
    public BranchHeader Branch { get; } = branch;
    public bool RequiresDeviceDateTime { get; } = requiresDeviceDateTime;
}
