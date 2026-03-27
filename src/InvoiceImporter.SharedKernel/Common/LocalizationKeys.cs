namespace InvoiceImporter.SharedKernel.Common;

public static class LocalizationKeys
{
    public const string Success = "SUCCESS";
    public const string UnhandledExceptionKey = "UNHANDLED_EXCEPTION_DETAILS";

    // Fields
    public const string DescriptionFieldKey = "FIELDS_DESCRIPTION";
    public const string EmailServerHostFieldKey = "FIELDS_EMAIL_HOST";
    public const string FromEmailFieldKey = "FIELDS_FROM_EMAIL";
    public const string NameFieldKey = "FIELDS_NAME";
    public const string TimeoutFieldKey = "FIELDS_TIMEOUT";

    // Problem Details titles
    public const string BadRequestKey = "PROBLEM_DETAILS_TITLE_BAD_REQUEST";
    public const string ConflictKey = "PROBLEM_DETAILS_TITLE_CONFLICT";
    public const string ExceptionKey = "PROBLEM_DETAILS_TITLE_EXCEPTION";
    public const string ForbiddenKey = "PROBLEM_DETAILS_TITLE_FORBIDDEN";
    public const string NotFoundKey = "PROBLEM_DETAILS_TITLE_NOT_FOUND";
    public const string UnauthorizedKey = "PROBLEM_DETAILS_TITLE_UNAUTHORIZED";
    public const string ValidationFailedKey = "PROBLEM_DETAILS_TITLE_VALIDATION";

    // Status
    public const string DeletedKey = "STATUS_DELETED";
    public const string DisabledKey = "STATUS_DISABLED";
    public const string EnabledKey = "STATUS_ENABLED";

    // Validations
    public const string CurrencyFormatKey = "VALIDATIONS_INVALID_FORMAT_CURRENCY";
    public const string OnlyLettersFormatKey = "VALIDATIONS_INVALID_FORMAT_ONLYLETTERS";
    public const string OnlyNumbersFormatKey = "VALIDATIONS_INVALID_FORMAT_ONLYNUMBER";
    public const string MaxLengthKey = "VALIDATIONS_MAX_LENGTH";
    public const string RequiredFieldKey = "VALIDATIONS_REQUIRED";
    public const string ValueOutOfRangeKey = "VALIDATIONS_VALUE_OUT_OF_RANGE";
    public const string UserNotAuthenticatedKey = "VALIDATIONS_USER_NOT_AUTHENTICATED";
    public const string WebSiteKey = "VALIDATIONS_INVALID_WEBSITE_ADDRESS";
}
