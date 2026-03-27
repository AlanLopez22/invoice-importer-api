namespace InvoiceImporter.SharedKernel.Common;

public class ValidationErrorResult : Result
{
    private ValidationErrorResult(string error, params ValidationError[] details)
        : base(Error.Validation(error))
    {
        Details = details;
    }

    public IReadOnlyList<ValidationError> Details { get; }

    public static ValidationErrorResult Failure(string error, ValidationError[] details) => new(error, details);
}
public static class ValidationErrorResultExtensions
{
    public static ValidationErrorResult ToValidationResult(this IEnumerable<ValidationFailure> errors, string error)
    {
        var validationDetails = errors
            .Select(s => new ValidationError(s.PropertyName, s.ErrorMessage))
            .ToArray();

        return ValidationErrorResult.Failure(error, validationDetails);
    }
}
