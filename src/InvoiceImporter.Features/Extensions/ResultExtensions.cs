namespace InvoiceImporter.Features.Extensions;

public static class ResultExtensions
{
    public static IResult ToMinimalApiResult(this Result result)
    {
        if (result.IsSuccess)
            return Results.NoContent();

        return result.Error.ErrorType switch
        {
            ErrorType.NotFound           => Results.NotFound(result.Error.Description),
            ErrorType.Conflict           => Results.Conflict(result.Error.Description),
            ErrorType.Validation         => Results.BadRequest(result.Error.Description),
            ErrorType.AccessForbidden    => Results.Forbid(),
            ErrorType.AccessUnAuthorized => Results.Unauthorized(),
            _                            => Results.Problem(result.Error.Description)
        };
    }

    public static IResult ToMinimalApiResult<T>(this Result<T> result)
    {
        if (result.IsSuccess)
            return Results.Ok(result.Value);

        return ((Result)result).ToMinimalApiResult();
    }
}
