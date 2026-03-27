namespace InvoiceImporter.Domain.Enums;

[SuppressMessage("Design", "CA1008:EnumsShouldHaveZeroValue", Justification = "Zero is not a valid SAT payment scheme.")]
public enum PaymentScheme
{
    [EnumMember(Value = "PUE")]
    SinglePayment = 1,

    [EnumMember(Value = "PPD")]
    DeferredPayment = 2
}
