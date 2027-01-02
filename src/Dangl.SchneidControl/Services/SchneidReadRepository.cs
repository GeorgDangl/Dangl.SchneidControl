using Dangl.Data.Shared;
using Dangl.SchneidControl.Models.Controllers.Values;
using Dangl.SchneidControl.Models.Enums;

namespace Dangl.SchneidControl.Services
{
    public class SchneidReadRepository : ISchneidReadRepository
    {
        private const string ModbusReadError = "Could not read the requested value from the Schneid controller.";

        private readonly ModbusConnectionManager _modbusConnectionManager;
        private readonly ILogger<SchneidReadRepository> _logger;

        public SchneidReadRepository(ModbusConnectionManager modbusConnectionManager,
            ILogger<SchneidReadRepository> logger)
        {
            _modbusConnectionManager = modbusConnectionManager;
            _logger = logger;
        }

        public Task<RepositoryResult<DecimalValue>> GetOuterTemperaturAsync()
        {
            return GetDecimal16BitValueAsync(600, 1, "°C");
        }

        public Task<RepositoryResult<DecimalValue>> GetTotalEnergyConsumptionAsync()
        {
            return GetDecimal32BitValueAsync(730, 1, "kWh");
        }

        public Task<RepositoryResult<DecimalValue>> GetCurrentHeatingPowerDrawAsync()
        {
            return GetDecimal32BitValueAsync(734, 0, "W");
        }

        public Task<RepositoryResult<DecimalValue>> GetTargetBufferTopTemperatureAsync()
        {
            return GetDecimal16BitValueAsync(55, 0, "°C");
        }

        public Task<RepositoryResult<DecimalValue>> GetTargetBoilerTemperatureAsync()
        {
            return GetDecimal16BitValueAsync(80, 0, "°C");
        }

        public Task<RepositoryResult<DecimalValue>> GetBufferTemperatureTopAsync()
        {
            return GetDecimal16BitValueAsync(695, 1, "°C");
        }

        public Task<RepositoryResult<DecimalValue>> GetBufferTemperatureBottomAsync()
        {
            return GetDecimal16BitValueAsync(696, 1, "°C");
        }

        public Task<RepositoryResult<DecimalValue>> GetBoilerTemperatureTopAsync()
        {
            return GetDecimal16BitValueAsync(690, 1, "°C");
        }

        public Task<RepositoryResult<DecimalValue>> GetBoilerTemperatureBottomAsync()
        {
            return GetDecimal16BitValueAsync(691, 1, "°C");
        }

        public Task<RepositoryResult<DecimalValue>> GetAdvanceTemperatureAsync()
        {
            return GetDecimal16BitValueAsync(602, 1, "°C");
        }

        public Task<RepositoryResult<DecimalValue>> GetPrimaryRefluxTemperatureAsync()
        {
            return GetDecimal16BitValueAsync(601, 1, "°C");
        }

        public Task<RepositoryResult<DecimalValue>> GetSecondaryRefluxTemperatureAsync()
        {
            return GetDecimal16BitValueAsync(603, 1, "°C");
        }

        public Task<RepositoryResult<DecimalValue>> GetValveOpeningAsync()
        {
            return GetDecimal16BitValueAsync(709, 0, "%");
        }

        public async Task<RepositoryResult<EnumValue<TransferStationStatus>>> GetTransferStationStatusAsync()
        {
            var integerValue = await GetDecimal16BitValueAsync(215, 0, string.Empty);
            if (!integerValue.IsSuccess)
            {
                return RepositoryResult<EnumValue<TransferStationStatus>>.Fail(integerValue.ErrorMessage);
            }

            var integer = Convert.ToInt32(integerValue.Value.Value);
            var enumValue = (TransferStationStatus)integer;
            return RepositoryResult<EnumValue<TransferStationStatus>>.Success(new EnumValue<TransferStationStatus> { Value = enumValue });
        }

        public async Task<RepositoryResult<StationDiagnosticsResponse>> GetStationDiagnosticsAsync(CancellationToken cancellationToken)
        {
            try
            {
                var registers = await _modbusConnectionManager.GetSignedRegistersAsync(601, 6, cancellationToken);
                var state = (TransferStationOperatingState)registers[5];
                if (!Enum.IsDefined(state))
                {
                    _logger.LogWarning("Unknown transfer station operating state {State} at offset 606", registers[5]);
                    state = TransferStationOperatingState.Unknown;
                }

                return RepositoryResult<StationDiagnosticsResponse>.Success(new StationDiagnosticsResponse(
                    state,
                    registers[1] / 10m,
                    registers[3] / 10m,
                    registers[0] / 10m,
                    registers[4] / 10m));
            }
            catch (Exception e) when (e is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                _logger.LogError(e, "Could not read transfer station diagnostics from offsets 601 through 606");
                return RepositoryResult<StationDiagnosticsResponse>.Fail(ModbusReadError);
            }
        }

        public async Task<RepositoryResult<EnumValue<HeatingCircuitStatus>>> GetHeatingCircuitStatus00Async()
        {
            var integerValue = await GetDecimal16BitValueAsync(617, 0, string.Empty);
            if (!integerValue.IsSuccess)
            {
                return RepositoryResult<EnumValue<HeatingCircuitStatus>>.Fail(integerValue.ErrorMessage);
            }

            var integer = Convert.ToInt32(integerValue.Value.Value);
            var enumValue = (HeatingCircuitStatus)integer;
            return RepositoryResult<EnumValue<HeatingCircuitStatus>>.Success(new EnumValue<HeatingCircuitStatus> { Value = enumValue });
        }

        public async Task<RepositoryResult<EnumValue<HeatingCircuitStatus>>> GetHeatingCircuitStatus01Async()
        {
            var integerValue = await GetDecimal16BitValueAsync(627, 0, string.Empty);
            if (!integerValue.IsSuccess)
            {
                return RepositoryResult<EnumValue<HeatingCircuitStatus>>.Fail(integerValue.ErrorMessage);
            }

            var integer = Convert.ToInt32(integerValue.Value.Value);
            var enumValue = (HeatingCircuitStatus)integer;
            return RepositoryResult<EnumValue<HeatingCircuitStatus>>.Success(new EnumValue<HeatingCircuitStatus> { Value = enumValue });
        }

        public async Task<RepositoryResult<EnumValue<HeatingCircuitStatus>>> GetHeatingCircuitStatus02Async()
        {
            var integerValue = await GetDecimal16BitValueAsync(637, 0, string.Empty);
            if (!integerValue.IsSuccess)
            {
                return RepositoryResult<EnumValue<HeatingCircuitStatus>>.Fail(integerValue.ErrorMessage);
            }

            var integer = Convert.ToInt32(integerValue.Value.Value);
            var enumValue = (HeatingCircuitStatus)integer;
            return RepositoryResult<EnumValue<HeatingCircuitStatus>>.Success(new EnumValue<HeatingCircuitStatus> { Value = enumValue });
        }

        public async Task<RepositoryResult<BoolValue>> GetBufferLoadingPumpStatusAsync()
        {
            var integerValue = await GetDecimal16BitValueAsync(699, 0, string.Empty);
            if (!integerValue.IsSuccess)
            {
                return RepositoryResult<BoolValue>.Fail(integerValue.ErrorMessage);
            }

            return RepositoryResult<BoolValue>.Success(new BoolValue { Value = integerValue.Value.Value == 1m });
        }

        public async Task<RepositoryResult<BoolValue>> GetBoilerLoadingPumpStatusAsync()
        {
            var integerValue = await GetDecimal16BitValueAsync(694, 0, string.Empty);
            if (!integerValue.IsSuccess)
            {
                return RepositoryResult<BoolValue>.Fail(integerValue.ErrorMessage);
            }

            return RepositoryResult<BoolValue>.Success(new BoolValue { Value = integerValue.Value.Value == 1m });
        }

        public async Task<RepositoryResult<BoolValue>> GetPumpStatusHeatingCircuit00Async()
        {
            var integerValue = await GetDecimal16BitValueAsync(616, 0, string.Empty);
            if (!integerValue.IsSuccess)
            {
                return RepositoryResult<BoolValue>.Fail(integerValue.ErrorMessage);
            }

            return RepositoryResult<BoolValue>.Success(new BoolValue { Value = integerValue.Value.Value == 1m });
        }

        public async Task<RepositoryResult<BoolValue>> GetPumpStatusHeatingCircuit01Async()
        {
            var integerValue = await GetDecimal16BitValueAsync(626, 0, string.Empty);
            if (!integerValue.IsSuccess)
            {
                return RepositoryResult<BoolValue>.Fail(integerValue.ErrorMessage);
            }

            return RepositoryResult<BoolValue>.Success(new BoolValue { Value = integerValue.Value.Value == 1m });
        }

        public async Task<RepositoryResult<BoolValue>> GetPumpStatusHeatingCircuit02Async()
        {
            var integerValue = await GetDecimal16BitValueAsync(636, 0, string.Empty);
            if (!integerValue.IsSuccess)
            {
                return RepositoryResult<BoolValue>.Fail(integerValue.ErrorMessage);
            }

            return RepositoryResult<BoolValue>.Success(new BoolValue { Value = integerValue.Value.Value == 1m });
        }

        public Task<RepositoryResult<DecimalValue>> GetHeatingCircuit00AdvanceTemperatureAsync()
        {
            return GetDecimal16BitValueAsync(610, 1, "°C");
        }

        public Task<RepositoryResult<DecimalValue>> GetHeatingCircuit01AdvanceTemperatureAsync()
        {
            return GetDecimal16BitValueAsync(620, 1, "°C");
        }

        public Task<RepositoryResult<DecimalValue>> GetHeatingCircuit02AdvanceTemperatureAsync()
        {
            return GetDecimal16BitValueAsync(630, 1, "°C");
        }

        private Task<RepositoryResult<DecimalValue>> GetDecimal16BitValueAsync(ushort address,
            int decimalPlaces,
            string unit)
        {
            return GetModbusValueAndConvertToDecimalAsync(() => _modbusConnectionManager.GetInteger16ValueAsync(address), decimalPlaces, unit);
        }

        private Task<RepositoryResult<DecimalValue>> GetDecimal32BitValueAsync(ushort address,
            int decimalPlaces,
            string unit)
        {
            return GetModbusValueAndConvertToDecimalAsync(() => _modbusConnectionManager.GetInteger32ValueAsync(address), decimalPlaces, unit);
        }

        private async Task<RepositoryResult<DecimalValue>> GetModbusValueAndConvertToDecimalAsync(Func<Task<uint>> action, int decimalPlaces, string unit)
        {
            try
            {
                var integerValue = await action();
                var decimalValue = Convert.ToDecimal(integerValue);
                while (decimalPlaces > 0)
                {
                    decimalValue /= 10;
                    decimalPlaces--;
                }

                return RepositoryResult<DecimalValue>.Success(new DecimalValue
                {
                    Value = decimalValue,
                    Unit = unit
                });
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Could not read the requested 32-bit value from the Schneid controller");
                return RepositoryResult<DecimalValue>.Fail(ModbusReadError);
            }
        }

        private async Task<RepositoryResult<DecimalValue>> GetModbusValueAndConvertToDecimalAsync(Func<Task<int>> action, int decimalPlaces, string unit)
        {
            try
            {
                var integerValue = await action();
                var decimalValue = Convert.ToDecimal(integerValue);
                while (decimalPlaces > 0)
                {
                    decimalValue /= 10;
                    decimalPlaces--;
                }

                return RepositoryResult<DecimalValue>.Success(new DecimalValue
                {
                    Value = decimalValue,
                    Unit = unit
                });
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Could not read the requested 16-bit value from the Schneid controller");
                return RepositoryResult<DecimalValue>.Fail(ModbusReadError);
            }
        }
    }
}
