using Dangl.Data.Shared;
using Dangl.SchneidControl.Controllers;
using Dangl.SchneidControl.Data;
using Dangl.SchneidControl.Models.Controllers.HeatMeterReplacements;
using Dangl.SchneidControl.Models.Enums;
using Dangl.SchneidControl.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace Dangl.SchneidControl.Tests;

public class OperationalAuditTests
{
    [Fact]
    public async Task SuccessfulControlOperationIsAudited()
    {
        var logger = new AuditLogger<ConfigurationController>();
        var controller = new ConfigurationController(new SuccessfulWriteRepository(), logger)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = CreateHttpContext("operator@example.test")
            }
        };

        var result = await controller.SetTargetBoilerTemperatureAsync(60);

        Assert.IsType<NoContentResult>(result);
        Assert.Contains("actor=operator@example.test", logger.Message);
        Assert.Contains("operation=SetTargetBoilerTemperature", logger.Message);
        Assert.Contains("register=80", logger.Message);
        Assert.Contains("value=60", logger.Message);
    }

    [Fact]
    public async Task HeatMeterReplacementCreationIsAudited()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<DataLoggingContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new DataLoggingContext(options);
        await context.Database.EnsureCreatedAsync();
        var logger = new AuditLogger<HeatMeterReplacementsController>();
        var controller = new HeatMeterReplacementsController(context, logger)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = CreateHttpContext("operator@example.test")
            }
        };

        var result = await controller.CreateHeatMeterReplacemenetAsync(new CreateHeatMeterReplacement
        {
            InitialValue = 10,
            OldMeterValue = 90,
            ReplacedAtUtc = DateTime.UtcNow
        });

        Assert.IsType<NoContentResult>(result);
        Assert.Contains("actor=operator@example.test", logger.Message);
        Assert.Contains("Heat meter replacement created", logger.Message);
        Assert.Contains("initialValue=100", logger.Message);
        Assert.Contains("oldMeterValue=900", logger.Message);
    }

    private static DefaultHttpContext CreateHttpContext(string name)
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(
            new ClaimsIdentity(
                [new Claim("name", name)],
                authenticationType: "Test",
                nameType: "name",
                roleType: "role"));
        return context;
    }

    private sealed class SuccessfulWriteRepository : ISchneidWriteRepository
    {
        public Task<RepositoryResult> SetTransferStationModeAsync(TransferStationStatus transferStationMode)
        {
            return Task.FromResult(RepositoryResult.Success());
        }

        public Task<RepositoryResult> SetTargetBufferTopTemperatureAsync(decimal targetTemperature)
        {
            return Task.FromResult(RepositoryResult.Success());
        }

        public Task<RepositoryResult> SetTargetBoilerTemperatureAsync(decimal targetTemperature)
        {
            return Task.FromResult(RepositoryResult.Success());
        }
    }

    private sealed class AuditLogger<T> : ILogger<T>
    {
        public string Message { get; private set; } = string.Empty;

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
            Message = formatter(state, exception);
        }
    }
}
