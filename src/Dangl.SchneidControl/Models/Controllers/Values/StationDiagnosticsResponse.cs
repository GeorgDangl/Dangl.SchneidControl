using Dangl.SchneidControl.Models.Enums;

namespace Dangl.SchneidControl.Models.Controllers.Values;

/// <summary>Reports the station's actual operating state and supply and return temperatures in degrees Celsius.</summary>
public sealed record StationDiagnosticsResponse(
    TransferStationOperatingState OperatingState,
    decimal SecondarySupplyTemperature,
    decimal SecondarySupplyTarget,
    decimal PrimaryReturnTemperature,
    decimal PrimaryReturnLimit);
