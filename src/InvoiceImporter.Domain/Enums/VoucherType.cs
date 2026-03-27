namespace InvoiceImporter.Domain.Enums;

[SuppressMessage("Design", "CA1008:EnumsShouldHaveZeroValue", Justification = "Zero is not a valid SAT voucher type.")]
public enum VoucherType
{
    [EnumMember(Value = "I")]
    Income = 1,

    [EnumMember(Value = "E")]
    Expense = 2,

    [EnumMember(Value = "T")]
    Transfer = 3,

    [EnumMember(Value = "N")]
    Payroll = 4,

    [EnumMember(Value = "P")]
    Payment = 5
}
