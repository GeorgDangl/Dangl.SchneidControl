using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Dangl.SchneidControl.Data;
using Dangl.SchneidControl.Models.Enums;
using Dangl.SchneidControl.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dangl.SchneidControl.Tests;

public class ModbusErrorHandlingTests
{
    [Fact]
    public async Task CircuitZeroReadsItsOwnRegistersAndPumpHistoryUsesCircuitsOneAndTwo()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var endpoint = (IPEndPoint)listener.LocalEndpoint;
        using var manager = new ModbusConnectionManager(endpoint.Address.ToString(), endpoint.Port);
        var repository = new SchneidReadRepository(manager, new TestLogger<SchneidReadRepository>());
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var server = ServeHoldingRegistersAsync(listener, new Dictionary<int, short>
        {
            [617] = (short)HeatingCircuitStatus.Lowering,
            [626] = 1,
            [627] = (short)HeatingCircuitStatus.Heating,
        }, timeout.Token);

        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<DataLoggingContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new DataLoggingContext(options);
        await context.Database.EnsureCreatedAsync();

        var logging = new DataLoggingService(context, repository);
        var status = await repository.GetHeatingCircuitStatus00Async().WaitAsync(timeout.Token);
        var pump = await repository.GetPumpStatusHeatingCircuit00Async().WaitAsync(timeout.Token);
        await logging.ReadAndSaveValuesAsync().WaitAsync(timeout.Token);
        var samples = await context.DataEntries
            .Where(e => e.LogEntryType == LogEntryType.HeatingCircuit1Pump ||
                        e.LogEntryType == LogEntryType.HeatingCircuit2Pump)
            .ToDictionaryAsync(e => e.LogEntryType, e => e.Value);
        manager.Dispose();
        var addresses = await server;

        Assert.True(status.IsSuccess, status.ErrorMessage);
        Assert.True(pump.IsSuccess, pump.ErrorMessage);
        Assert.Equal(HeatingCircuitStatus.Lowering, status.Value.Value);
        Assert.False(pump.Value.Value);
        Assert.Equal(1, samples[LogEntryType.HeatingCircuit1Pump]);
        Assert.Equal(0, samples[LogEntryType.HeatingCircuit2Pump]);
        Assert.Equal(new ushort[] { 617, 616, 626, 636 },
            addresses.Where(address => address is 617 or 616 or 626 or 636));
    }

    [Theory]
    [InlineData(2, TransferStationOperatingState.ReturnTemperatureLimited)]
    [InlineData(3, TransferStationOperatingState.PowerLimited)]
    [InlineData(99, TransferStationOperatingState.Unknown)]
    public async Task StationDiagnosticsDecodeOperatingStateAndTenthsOfDegrees(
        short rawState,
        TransferStationOperatingState expectedState)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var endpoint = (IPEndPoint)listener.LocalEndpoint;
        using var manager = new ModbusConnectionManager(endpoint.Address.ToString(), endpoint.Port);
        var repository = new SchneidReadRepository(manager, new TestLogger<SchneidReadRepository>());
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var server = ServeHoldingRegistersAsync(listener, new Dictionary<int, short>
        {
            [601] = -25,
            [602] = 524,
            [603] = 197,
            [604] = 580,
            [605] = 403,
            [606] = rawState,
        }, timeout.Token);

        var result = await repository.GetStationDiagnosticsAsync(timeout.Token);
        manager.Dispose();
        Assert.Equal((ushort)601, Assert.Single(await server));
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(expectedState, result.Value.OperatingState);
        Assert.Equal(52.4m, result.Value.SecondarySupplyTemperature);
        Assert.Equal(58m, result.Value.SecondarySupplyTarget);
        Assert.Equal(-2.5m, result.Value.PrimaryReturnTemperature);
        Assert.Equal(40.3m, result.Value.PrimaryReturnLimit);
    }

    private static async Task<List<ushort>> ServeHoldingRegistersAsync(
        TcpListener listener,
        IReadOnlyDictionary<int, short> registers,
        CancellationToken cancellationToken)
    {
        using var client = await listener.AcceptTcpClientAsync(cancellationToken);
        using var stream = client.GetStream();
        var request = new byte[12];
        var addresses = new List<ushort>();
        while (await stream.ReadAsync(request.AsMemory(0, 1), cancellationToken) != 0)
        {
            await stream.ReadExactlyAsync(request.AsMemory(1), cancellationToken);
            Assert.Equal(3, request[7]);
            var address = BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(8));
            addresses.Add(address);
            var byteCount = 2 * BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(10));
            var response = new byte[9 + byteCount];
            request.AsSpan(0, 8).CopyTo(response);
            BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(4), (ushort)(3 + byteCount));
            response[8] = (byte)byteCount;
            for (var i = 0; i < byteCount / 2; i++)
            {
                BinaryPrimitives.WriteInt16BigEndian(response.AsSpan(9 + i * 2), registers.GetValueOrDefault(address + i));
            }
            await stream.WriteAsync(response, cancellationToken);
        }

        return addresses;
    }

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
