namespace Microsoft.AspNetCore.Mvc;

/// <summary>
/// An <see cref="ObjectResult"/> that produces an HTTP 500 (Internal Server Error) response with a <see cref="ProblemDetails"/> payload.
/// </summary>
public class InternalServerErrorResult : ObjectResult
{
    /// <summary>
    /// Initializes a new <see cref="InternalServerErrorResult"/> with HTTP status 500 and a <see cref="ProblemDetails"/> value.
    /// </summary>
    /// <param name="detail">Optional human-readable error detail assigned to <see cref="ProblemDetails.Detail"/>.</param>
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
