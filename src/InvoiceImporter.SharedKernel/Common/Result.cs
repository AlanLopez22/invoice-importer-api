namespace InvoiceImporter.SharedKernel.Common;

public class Result
{
    protected Result()
        : this(true, Error.None)
    {
    }

    protected Result(Error error)
        : this(false, error)
    {
    }

    protected Result(bool isSuccess, Error error)
    {
        if (isSuccess && error != Error.None ||
            !isSuccess && error == Error.None)
        {
            throw new ArgumentException("Invalid error provided", nameof(error));
        }

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public Error Error { get; }

    [SuppressMessage("Usage", "CA2225:OperatorOverloadsHaveNamedAlternates", Justification = "Named alternates Success() and Failure() are provided.")]
    public static implicit operator Result(Error error) => new(error);

    public static Result Success() => new();

    public static Result Failure(Error error) => new(error);
}

public sealed class Result<T> : Result
{
    private Result(T value)
        : base()
    {
        Value = value;
    }

    private Result(Error error)
        : base(error)
    {
    }

    public T? Value { get; }

    [SuppressMessage("Design", "CA1000:DoNotDeclareStaticMembersOnGenericTypes", Justification = "Factory methods on generic type are intentional API design.")]
    [SuppressMessage("Usage", "CA2225:OperatorOverloadsHaveNamedAlternates", Justification = "Named alternates Success() and Failure() are provided.")]
    public static Result<T> Success(T value) => new(value);

    [SuppressMessage("Design", "CA1000:DoNotDeclareStaticMembersOnGenericTypes", Justification = "Factory methods on generic type are intentional API design.")]
    public static new Result<T> Failure(Error error) => new(error);

    [SuppressMessage("Usage", "CA2225:OperatorOverloadsHaveNamedAlternates", Justification = "Named alternates Success() and Failure() are provided.")]
    public static implicit operator Result<T>(T value) => new(value);

    [SuppressMessage("Usage", "CA2225:OperatorOverloadsHaveNamedAlternates", Justification = "Named alternates Success() and Failure() are provided.")]
    public static implicit operator Result<T>(Error error) => new(error);
}

public static class ResultConstants
{
    public static readonly Dictionary<ErrorType, string> LocalizationKeys = new()
    {
        { ErrorType.AccessForbidden, "PROBLEM_DETAILS_TITLE_FORBIDDEN" },
        { ErrorType.AccessUnAuthorized, "PROBLEM_DETAILS_TITLE_UNAUTHORIZED" },
        { ErrorType.Conflict, "PROBLEM_DETAILS_TITLE_CONFLICT" },
        { ErrorType.Failure, "PROBLEM_DETAILS_TITLE_BAD_REQUEST" },
        { ErrorType.NotFound, "PROBLEM_DETAILS_TITLE_NOT_FOUND" },
        { ErrorType.Validation, "PROBLEM_DETAILS_TITLE_VALIDATION" },
        { ErrorType.None, "PROBLEM_DETAILS_TITLE_EXCEPTION" },
    };
}