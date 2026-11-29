using Microsoft.AspNetCore.Mvc;

namespace FclEx.Utils;

public static class OperationResultExtensions
{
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

    public static IActionResult ToActionResult<T>(this OperationResult<T> result, Func<Exception, string> errorFormatter)
    {
        return result.ToActionResult((ex, _) => errorFormatter(ex));
    }

    public static IActionResult ToActionResult<T>(this OperationResult<T> result)
    {
        return result.ToActionResult((ex, _) => ex.Message);
    }
}
