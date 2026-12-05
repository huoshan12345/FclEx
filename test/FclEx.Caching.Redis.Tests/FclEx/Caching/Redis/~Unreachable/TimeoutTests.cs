namespace FclEx.Caching.Redis._Unreachable;

public class TimeoutTests(RedisUnreachableTestsFixture fixture) : RedisUnreachableTests(fixture)
{
    [Fact]
    public void SetTimeout_Test()
    {
        var configOptions = ConnectionProvider.ConfigurationOptions;
        Assert.NotNull(configOptions);
        Assert.Single(configOptions.EndPoints);
        Assert.Equal(10, configOptions.ConnectTimeout);
    }

    [RetryFact]
    public async Task WaitTimeout_Test()
    {
        var timeout = ConnectionProvider.ConfigurationOptions!.ConnectTimeout;
        var (successful, _, _, elapsed) = await Operation.ExecuteAsync(
            t => RedisBackend.GetAsync<string>("test", t),
            TimeSpan.FromMilliseconds(timeout));

        Assert.False(successful);
        Assert.True(elapsed.TotalMilliseconds < timeout + 500, elapsed.TotalSeconds.ToString(CultureInfo.InvariantCulture));
    }
}
