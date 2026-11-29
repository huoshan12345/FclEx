namespace Microsoft.AspNetCore.Mvc;

public class InternalServerErrorResult : ObjectResult
{
    public InternalServerErrorResult(string? detail = null) : base(new ProblemDetails
    {
        Status = StatusCodes.Status500InternalServerError,
        Title = "Internal Server Error",
        Detail = detail
    })
    {
        StatusCode = StatusCodes.Status500InternalServerError;
    }
}
