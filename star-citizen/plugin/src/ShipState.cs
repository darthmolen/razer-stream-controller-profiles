using Sc.Game.Telemetry.V1;

namespace ScTelemetryDeck;

public enum Link { Offline, NoPassphrase, WrongPassphrase, Connected }

/// <summary>What the buttons need from one telemetry frame. Equal states draw equal buttons.</summary>
public sealed record ShipState
{
    public static readonly ShipState Offline = new();

    public Link Link { get; init; } = Link.Offline;
    public bool InShip { get; init; }

    /// <summary>Walking or floating, not in a seat.</summary>
    public bool OnFoot { get; init; }
    public VehicleMasterMode Mode { get; init; }
    public ActorOperatorMode Seat { get; init; }
    public VehicleComponentDeploymentState Gear { get; init; }
    public VehicleComponentDeploymentState Vtol { get; init; }
    public bool? Coupled { get; init; }
    public bool? GimbalsLocked { get; init; }

    public bool? Staggered { get; init; }
    public bool? Limiter { get; init; }
    public bool? Proximity { get; init; }
    public bool? Lights { get; init; }
    public bool? Power { get; init; }
    public bool? Thrusters { get; init; }
    public bool? Weapons { get; init; }
    public bool? ShieldPower { get; init; }
    public bool? DoorsOpen { get; init; }
    public bool? DoorsLocked { get; init; }

    public bool ShieldsOff { get; init; }

    public static ShipState From(TelemetryStreamResponse frame)
    {
        var ship = frame.Vehicle?.State;
        var settings = ship?.Flight?.Settings;
        var flight = ship?.Flight?.State;
        var power = ship?.Power;
        var doors = ship?.Doors;
        return new ShipState
        {
            Link = Link.Connected,
            InShip = ship is not null,
            Mode = ship?.MasterMode?.Mode ?? VehicleMasterMode.Unspecified,
            Seat = frame.Actor?.State?.OperatorMode ?? ActorOperatorMode.Unspecified,
            Gear = flight?.Gear ?? VehicleComponentDeploymentState.Unspecified,
            Vtol = flight?.Vtol ?? VehicleComponentDeploymentState.Unspecified,
            Coupled = Setting(settings?.IfcsCoupled),
            GimbalsLocked = frame.Weapons?.Settings?.GimbalsLocked,
            ShieldsOff = ship?.Shields is not null && power?.ShieldGenerators != true,
            OnFoot = frame.Actor?.State?.Locomotion is ActorLocomotionState.OnFoot or ActorLocomotionState.Eva,
            Staggered = frame.Weapons?.Settings?.StaggeredFire,
            Limiter = Setting(settings?.IfcsSpeedLimiter),
            Proximity = Setting(settings?.IfcsProximityAssist),
            Lights = ship?.LightsEnabled,
            Power = power?.Powerplants,
            Thrusters = power?.Engines,
            Weapons = power?.Weapons,
            ShieldPower = ship?.Shields is null ? null : power?.ShieldGenerators,
            DoorsOpen = doors is null or { OpenState: VehicleDoorState.Types.DoorOpenState.Unspecified }
                ? null : doors.OpenState == VehicleDoorState.Types.DoorOpenState.Opened,
            DoorsLocked = doors is null or { LockState: VehicleDoorState.Types.DoorLockState.Unspecified }
                ? null : doors.LockState == VehicleDoorState.Types.DoorLockState.Locked,
        };
    }

    private static bool? Setting(Availability? value) => value is { Enabled: true } ? value.Active : null;
}
