namespace Microsoft.AspNetCore.Mvc;

public class InternalServerErrorResultTests
{
    [Fact]
    public void Constructor_WithoutDetail_SetsStatus500AndProblemDetails()
    {
        var result = new InternalServerErrorResult();

        Assert.Equal(StatusCodes.Status500InternalServerError, result.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(result.Value);
        Assert.Equal(StatusCodes.Status500InternalServerError, problem.Status);
        Assert.Equal("Internal Server Error", problem.Title);
        Assert.Null(problem.Detail);
    }

    [Fact]
    public void Constructor_WithDetail_SetsProblemDetailsDetail()
    {
        var result = new InternalServerErrorResult("Database connection failed");

        Assert.Equal(StatusCodes.Status500InternalServerError, result.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(result.Value);
        Assert.Equal(StatusCodes.Status500InternalServerError, problem.Status);
        Assert.Equal("Internal Server Error", problem.Title);
        Assert.Equal("Database connection failed", problem.Detail);
    }
}
