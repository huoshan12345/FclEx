using Microsoft.AspNetCore.Mvc;

namespace FclEx.Utils;

/// <summary>
/// Extension methods for converting <see cref="OperationResult{T}"/> instances to ASP.NET Core action results.
/// </summary>
public static class OperationResultExtensions
{
    /// <summary>
    /// Converts an <see cref="OperationResult{T}"/> into an <see cref="IActionResult"/>.
    /// </summary>
    /// <typeparam name="T">The declared result value type.</typeparam>
    /// <param name="result">The operation result to convert.</param>
    /// <param name="errorFormatter">
    /// Formats the failure exception and elapsed duration into the <see cref="ProblemDetails.Detail"/> value of the 500 response.
    /// Invoked only when <paramref name="result"/> represents a failure.
    /// </param>
    /// <returns>
    /// On success, a <see cref="ContentResult"/> with HTTP 200 when <typeparamref name="T"/> is <see cref="string"/>,
    /// or an <see cref="OkObjectResult"/> with <see cref="ObjectResult.DeclaredType"/> set to <typeparamref name="T"/> for other types;
    /// on failure, an <see cref="InternalServerErrorResult"/> containing the formatted error detail.
    /// </returns>
    public static IActionResult ToActionResult<T>(this OperationResult<T> result, Func<Exception, TimeSpan, string> errorFormatter)
    {
        var type = typeof(T);
        return result.IsSuccess
            ? type == typeof(string)
                ? new ContentResult
                {
                    Content = result.Value.ToString(),
                    StatusCode = StatusCodes.Status200OK,
                }
                : new OkObjectResult(result.Value) { DeclaredType = type }
            : new InternalServerErrorResult(errorFormatter(result.Exception, result.Elapsed));
    }

    /// <summary>
    /// Converts an <see cref="OperationResult{T}"/> into an <see cref="IActionResult"/>, formatting failure details from the exception.
    /// </summary>
    /// <typeparam name="T">The declared result value type.</typeparam>
    /// <param name="result">The operation result to convert.</param>
    /// <param name="errorFormatter">
    /// Formats the failure exception into the <see cref="ProblemDetails.Detail"/> value of the 500 response.
    /// Invoked only when <paramref name="result"/> represents a failure.
    /// </param>
    /// <returns>
    /// On success, a <see cref="ContentResult"/> (for <see cref="string"/>) or an <see cref="OkObjectResult"/> (for other types);
    /// on failure, an <see cref="InternalServerErrorResult"/> containing the formatted error detail.
    /// </returns>
    public static IActionResult ToActionResult<T>(this OperationResult<T> result, Func<Exception, string> errorFormatter)
    {
        return result.ToActionResult((ex, _) => errorFormatter(ex));
    }

    /// <summary>
    /// Converts an <see cref="OperationResult{T}"/> into an <see cref="IActionResult"/>, using the failure exception's <see cref="Exception.Message"/> as the error detail.
    /// </summary>
    /// <typeparam name="T">The declared result value type.</typeparam>
    /// <param name="result">The operation result to convert.</param>
    /// <returns>
    /// On success, a <see cref="ContentResult"/> (for <see cref="string"/>) or an <see cref="OkObjectResult"/> (for other types);
    /// on failure, an <see cref="InternalServerErrorResult"/> whose detail is <see cref="Exception.Message"/>.
    /// </returns>
    public static IActionResult ToActionResult<T>(this OperationResult<T> result)
    {
        return result.ToActionResult((ex, _) => ex.Message);
    }
}
