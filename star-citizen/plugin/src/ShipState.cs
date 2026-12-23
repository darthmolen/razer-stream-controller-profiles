using Sc.Game.Telemetry.V1;

namespace ScTelemetryDeck;

public enum Link { Offline, NoPassphrase, WrongPassphrase, Connected }

/// <summary>What the buttons need from one telemetry frame. Equal states draw equal buttons.</summary>
public sealed record ShipState
{
    public static readonly ShipState Offline = new();

    public Link Link { get; init; } = Link.Offline;
    public bool InShip { get; init; }
    public VehicleMasterMode Mode { get; init; }
    public ActorOperatorMode Seat { get; init; }
    public VehicleComponentDeploymentState Gear { get; init; }
    public VehicleComponentDeploymentState Vtol { get; init; }
    public VehicleComponentDeploymentState Wings { get; init; }
    public bool? Coupled { get; init; }
    public bool? GSafe { get; init; }
    public bool? GimbalsLocked { get; init; }

    /// <summary>Shield level in steps of 10 percent; null when the shields are off or absent.</summary>
    public int? ShieldPercent { get; init; }
    public bool ShieldsOff { get; init; }

    public static ShipState From(TelemetryStreamResponse frame)
    {
        var ship = frame.Vehicle?.State;
        var settings = ship?.Flight?.Settings;
        var flight = ship?.Flight?.State;
        var shieldsOn = ship?.Power?.ShieldGenerators ?? false;
        return new ShipState
        {
            Link = Link.Connected,
            InShip = ship is not null,
            Mode = ship?.MasterMode?.Mode ?? VehicleMasterMode.Unspecified,
            Seat = frame.Actor?.State?.OperatorMode ?? ActorOperatorMode.Unspecified,
            Gear = flight?.Gear ?? VehicleComponentDeploymentState.Unspecified,
            Vtol = flight?.Vtol ?? VehicleComponentDeploymentState.Unspecified,
            Wings = flight?.Transformation ?? VehicleComponentDeploymentState.Unspecified,
            Coupled = Setting(settings?.IfcsCoupled),
            GSafe = Setting(settings?.IfcsGSafe),
            GimbalsLocked = frame.Weapons?.Settings?.GimbalsLocked,
            ShieldPercent = shieldsOn && ship?.Shields is { } s ? (int)MathF.Round(s.Level * 10) * 10 : null,
            ShieldsOff = ship?.Shields is not null && !shieldsOn,
        };
    }

    private static bool? Setting(Availability? value) => value is { Enabled: true } ? value.Active : null;
}
