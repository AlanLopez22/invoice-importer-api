namespace InvoiceImporter.Domain;

[SuppressMessage("Design", "CA1008:EnumsShouldHaveZeroValue", Justification = "Zero is not a valid domain status.")]
public enum EnabledStatus
{
    [EnumMember(Value = "Enabled")]
    Enabled = 1,
    [EnumMember(Value = "Disabled")]
    Disabled = 2,
    [EnumMember(Value = "Deleted")]
    Deleted = 3
}

public static class EnabledStatusExtensions
{
    public static bool ToBoolean(this EnabledStatus status)
    {
        return status == EnabledStatus.Enabled;
    }

    public static EnabledStatus ToEnabledStatus(this bool enabled)
    {
        return enabled ? EnabledStatus.Enabled : EnabledStatus.Disabled;
    }
}
