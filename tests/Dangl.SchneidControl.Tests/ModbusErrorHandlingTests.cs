using Dangl.SchneidControl.Services;
using Microsoft.Extensions.Logging;

namespace Dangl.SchneidControl.Tests;

public class ModbusErrorHandlingTests
{
    [Theory]
    [InlineData(49)]
    [InlineData(71)]
    public async Task BoilerTemperatureRejectsValuesOutsideConfiguredRange(decimal value)
    {
        using var manager = new ModbusConnectionManager("127.0.0.1", 1);
        var repository = new SchneidWriteRepository(
            manager,
            new TestLogger<SchneidWriteRepository>());

        var result = await repository.SetTargetBoilerTemperatureAsync(value);

        Assert.False(result.IsSuccess);
        Assert.Equal("Please specify a range between 50 and 70", result.ErrorMessage);
    }

    [Fact]
    public async Task ReadErrorsAreLoggedWithoutExposingExceptionDetails()
    {
        using var manager = new ModbusConnectionManager("127.0.0.1", 1);
        var logger = new TestLogger<SchneidReadRepository>();
        var repository = new SchneidReadRepository(manager, logger);

        var result = await repository.GetOuterTemperaturAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(
            "Could not read the requested value from the Schneid controller.",
            result.ErrorMessage);
        Assert.DoesNotContain("System.", result.ErrorMessage);
        Assert.NotNull(logger.Exception);
    }

    [Fact]
    public async Task WriteErrorsAreLoggedWithoutExposingExceptionDetails()
    {
        using var manager = new ModbusConnectionManager("127.0.0.1", 1);
        var logger = new TestLogger<SchneidWriteRepository>();
        var repository = new SchneidWriteRepository(manager, logger);

        var result = await repository.SetTargetBoilerTemperatureAsync(60);

        Assert.False(result.IsSuccess);
        Assert.Equal("Could not update the Schneid controller.", result.ErrorMessage);
        Assert.DoesNotContain("System.", result.ErrorMessage);
        Assert.NotNull(logger.Exception);
    }

    private sealed class TestLogger<T> : ILogger<T>
    {
        public Exception? Exception { get; private set; }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Exception = exception;
        }
    }
}
