namespace InvoiceImporter.Features.Extensions;

public static class ResultExtensions
{
    public static IResult ToMinimalApiResult(this Result result)
    {
        if (result.IsSuccess)
        {
            return Results.NoContent();
        }

        return result.Error.ErrorType switch
        {
            ErrorType.NotFound           => Results.Problem(detail: result.Error.Description, statusCode: StatusCodes.Status404NotFound, title: "Not Found"),
            ErrorType.Conflict           => Results.Problem(detail: result.Error.Description, statusCode: StatusCodes.Status409Conflict, title: "Conflict"),
            ErrorType.Validation         => Results.Problem(detail: result.Error.Description, statusCode: StatusCodes.Status400BadRequest, title: "Bad Request"),
            ErrorType.AccessForbidden    => Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden"),
            ErrorType.AccessUnAuthorized => Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Unauthorized"),
            _                            => Results.Problem(detail: result.Error.Description, statusCode: StatusCodes.Status500InternalServerError, title: "Internal Server Error")
        };
    }

    public static IResult ToMinimalApiResult<T>(this Result<T> result)
    {
        if (result.IsSuccess)
        {
            return Results.Ok(result.Value);
        }

        return ((Result)result).ToMinimalApiResult();
    }
}
