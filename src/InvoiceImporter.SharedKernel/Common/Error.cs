namespace InvoiceImporter.SharedKernel.Common;

[SuppressMessage("Naming", "CA1716:IdentifiersShouldNotMatchKeywords", Justification = "'Error' is an intentional domain type name.")]
public sealed record Error(string Description, ErrorType ErrorType)
{
    public static readonly Error None = new(string.Empty, ErrorType.None);

    public static Error Failure(string description) =>
        new(description, ErrorType.Failure);

    public static Error NotFound(string description) =>
        new(description, ErrorType.NotFound);

    public static Error Validation(string description) =>
        new(description, ErrorType.Validation);

    public static Error Conflict(string description) =>
        new(description, ErrorType.Conflict);

    public static Error AccessUnAuthorized(string description) =>
        new(description, ErrorType.AccessUnAuthorized);

    public static Error AccessForbidden(string description) =>
        new(description, ErrorType.AccessForbidden);
}

public sealed record ValidationError(string Field, string Message)
{
}