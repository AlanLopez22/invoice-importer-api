using ValidationResult = FluentValidation.Results.ValidationResult;

namespace InvoiceImporter.SharedKernel.Common.Exceptions;

public class SettingsException : Exception
{
    public ValidationResult? Result { get; }

    public SettingsException()
        : this(string.Empty, (ValidationResult?)null)
    {
    }

    public SettingsException(string message)
        : this(message, (ValidationResult?)null)
    {
    }

    public SettingsException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public SettingsException(string errorMessage, ValidationResult? result)
        : base(errorMessage)
    {
        Result = result;
    }

    public SettingsException(ValidationResult result)
        : this(string.Empty, result)
    {
    }
}
