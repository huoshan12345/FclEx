using Microsoft.AspNetCore.Mvc;

namespace FclEx.Utils;

public class OperationResultExtensionsTests
{
    [Fact]
    public void ToActionResult_WhenStringSuccess_ReturnsOkContentResult()
    {
        var result = OperationResult<string>.FromSuccess("hello");

        var actionResult = result.ToActionResult();

        var content = Assert.IsType<ContentResult>(actionResult);
        Assert.Equal(StatusCodes.Status200OK, content.StatusCode);
        Assert.Equal("hello", content.Content);
    }

    [Fact]
    public void ToActionResult_WhenNonStringSuccess_ReturnsOkObjectResultWithDeclaredType()
    {
        var payload = new SamplePayload(42, "ok");
        var result = OperationResult<SamplePayload>.FromSuccess(payload);

        var actionResult = result.ToActionResult();

        var ok = Assert.IsType<OkObjectResult>(actionResult);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
        Assert.Same(payload, ok.Value);
        Assert.Equal(typeof(SamplePayload), ok.DeclaredType);
    }

    [Fact]
    public void ToActionResult_WhenDeclaredTypeIsObjectHoldingString_ReturnsOkObjectResult()
    {
        var result = OperationResult<object>.FromSuccess("text");

        var actionResult = result.ToActionResult();

        var ok = Assert.IsType<OkObjectResult>(actionResult);
        Assert.Equal("text", ok.Value);
        Assert.Equal(typeof(object), ok.DeclaredType);
    }

    [Fact]
    public void ToActionResult_WhenSuccess_DoesNotInvokeErrorFormatter()
    {
        var invoked = false;
        var result = OperationResult<int>.FromSuccess(7);

        var actionResult = result.ToActionResult((_, _) =>
        {
            invoked = true;
            return "error";
        });

        Assert.False(invoked);
        var ok = Assert.IsType<OkObjectResult>(actionResult);
        Assert.Equal(7, ok.Value);
        Assert.Equal(typeof(int), ok.DeclaredType);
    }

    [Fact]
    public void ToActionResult_DefaultOverload_WhenFailure_UsesExceptionMessage()
    {
        var result = OperationResult<int>.FromError(new InvalidOperationException("boom"));

        var actionResult = result.ToActionResult();

        var error = Assert.IsType<InternalServerErrorResult>(actionResult);
        Assert.Equal(StatusCodes.Status500InternalServerError, error.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(error.Value);
        Assert.Equal("boom", problem.Detail);
    }

    [Fact]
    public void ToActionResult_WithExceptionFormatter_WhenFailure_UsesFormattedDetail()
    {
        var exception = new InvalidOperationException("boom");
        var result = OperationResult<string>.FromError(exception, TimeSpan.FromMilliseconds(250));

        var actionResult = result.ToActionResult(ex => $"{ex.GetType().Name}: {ex.Message}");

        var error = Assert.IsType<InternalServerErrorResult>(actionResult);
        var problem = Assert.IsType<ProblemDetails>(error.Value);
        Assert.Equal("InvalidOperationException: boom", problem.Detail);
    }

    [Fact]
    public void ToActionResult_WithExceptionAndElapsedFormatter_WhenFailure_PassesBothArguments()
    {
        var exception = new TimeoutException("timed out");
        var elapsed = TimeSpan.FromMilliseconds(1250);
        var result = OperationResult<int>.FromError(exception, elapsed);

        var actionResult = result.ToActionResult((ex, duration) => $"{ex.Message} ({duration.TotalMilliseconds}ms)");

        var error = Assert.IsType<InternalServerErrorResult>(actionResult);
        var problem = Assert.IsType<ProblemDetails>(error.Value);
        Assert.Equal("timed out (1250ms)", problem.Detail);
    }

    private sealed record SamplePayload(int Id, string Name);
}
