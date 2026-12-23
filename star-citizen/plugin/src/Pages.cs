using Sc.Game.Telemetry.V1;
using Deploy = Sc.Game.Telemetry.V1.VehicleComponentDeploymentState;

namespace ScTelemetryDeck;

public enum Page { Scm, Nav }

/// <summary>How one button looks right now.</summary>
public sealed record Look(string Label, string Icon, string Color, string Note = "", bool Lit = false, bool Dim = false);

/// <summary>One button: how it looks in a state, and the single game action a press sends.</summary>
public sealed record DeckButton(string Id, Func<ShipState, Look> Look, Func<ShipState, string?> Action);

public static class Pages
{
    public const string Red = "#F0594E", Cyan = "#5CC8E8", Amber = "#F2A93B", Green = "#7BD88F", Grey = "#5A6570";

    private static readonly DeckButton[] Tabs =
    [
        new("scm", s => new("SCM", "delapouite_starfighter", Red, ScmNote(s), IsScm(s)), _ => "v_master_mode_set_scm"),
        new("nav", s => new("NAV", "lorc_ringed-planet", Cyan, IsNav(s) && s.ShieldsOff ? "NO SHIELDS" : "", IsNav(s)),
            _ => "v_master_mode_set_nav"),
        Seat("mining", "MINING", "lorc_mining", Amber, ActorOperatorMode.Mining, "v_set_mining_mode"),
        Seat("salvage", "SALVAGE", "sbed_circular-saw", Green, ActorOperatorMode.Salvage, "v_set_salvage_mode"),
    ];

    private static readonly Dictionary<Page, DeckButton[]> All = new()
    {
        [Page.Scm] =
        [
            .. Tabs,
            Seat("guns", "GUNS", "lorc_bullets", Red, ActorOperatorMode.Combat, "v_set_guns_mode"),
            // The game lists no "missiles" action, so this steps the seat mode once; a second press returns to guns.
            new("missiles",
                s => new("MISSILES", "lorc_missile-swarm", Red, Lit: s.Seat == ActorOperatorMode.Missile),
                s => s.Seat == ActorOperatorMode.Missile ? "v_set_guns_mode" : "v_operator_mode_cycle_forward"),
            Toggle("gimbal", "GIMBAL", "delapouite_convergence-target", Red, s => !s.GimbalsLocked, "FREE", "LOCKED",
                "v_weapon_gimbals_state_toggle"),
            Ping(Red),
            Toggle("coupled", "COUPLED", "lorc_cog-lock", Red, s => s.Coupled, "ON", "OFF", "v_ifcs_vector_decoupling_toggle"),
            Toggle("gsafe", "G-SAFE", "lorc_heavy-lightning", Red, s => s.GSafe, "ON", "OFF", "v_ifcs_toggle_gforce_safety"),
            Wings(Red),
            Scan(Red),
        ],
        [Page.Nav] =
        [
            .. Tabs,
            Seat("quantum", "QUANTUM", "lorc_rocket-flight", Cyan, ActorOperatorMode.QuantumNavigation, "v_set_quantum_mode"),
            new("starmap", _ => new("STAR MAP", "lorc_compass", Cyan), _ => "v_starmap"),
            Scan(Cyan),
            Ping(Cyan),
            new("landing", _ => new("LANDING", "delapouite_control-tower", Cyan), _ => "v_atc_request"),
            Moving("gear", "GEAR", "lorc_anchor", Cyan, s => s.Gear, "DOWN", "UP", "v_toggle_landing_system"),
            Moving("vtol", "VTOL", "delapouite_rocket-thruster", Cyan, s => s.Vtol, "ON", "OFF", "v_vtol_toggle"),
            Wings(Cyan),
        ],
    };

    public static IReadOnlyList<DeckButton> For(Page page) => All[page];

    /// <summary>The page for the ship's master mode; the current page when the mode names none.</summary>
    public static Page Follow(ShipState state, Page current) =>
        IsScm(state) ? Page.Scm : IsNav(state) ? Page.Nav : current;

    /// <summary>The look to draw: greyed when the game can't be reached or the player isn't in a ship.</summary>
    public static Look Draw(DeckButton button, ShipState state)
    {
        var look = button.Look(state);
        if (state.Link == Link.Connected && state.InShip)
        {
            return look;
        }

        var note = button.Id != "scm" ? "" : state.Link switch
        {
            Link.Offline => "OFFLINE",
            Link.NoPassphrase => "NO PASSPHR.",
            Link.WrongPassphrase => "BAD PASSPHR.",
            _ => "NO SHIP",
        };
        return look with { Note = note, Lit = false, Dim = true };
    }

    /// <summary>The action a press may send now, or null when the button does nothing in this state.</summary>
    public static string? Press(DeckButton button, ShipState state) =>
        state.Link == Link.Connected && state.InShip && !button.Look(state).Dim ? button.Action(state) : null;

    private static bool IsScm(ShipState s) => s.Mode is VehicleMasterMode.Scm or VehicleMasterMode.Stealth;

    private static bool IsNav(ShipState s) => s.Mode == VehicleMasterMode.Navigation;

    private static string ScmNote(ShipState s) =>
        s.Mode == VehicleMasterMode.Stealth ? "STEALTH" : IsScm(s) && s.ShieldPercent is { } p ? $"SHIELD {p}" : "";

    private static DeckButton Seat(string id, string label, string icon, string color, ActorOperatorMode mode, string action) =>
        new(id, s => new(label, icon, color, Lit: s.Seat == mode), _ => action);

    private static DeckButton Ping(string color) => new("ping", _ => new("PING", "lorc_radar-sweep", color), _ => "v_invoke_ping");

    private static DeckButton Scan(string color) =>
        Seat("scan", "SCAN", "delapouite_radar-cross-section", color, ActorOperatorMode.Scanning, "v_set_scan_mode");

    private static DeckButton Wings(string color) =>
        Moving("wings", "WINGS", "lorc_steelwing-emblem", color, s => s.Wings, "OPEN", "CLOSED", "v_transform_cycle");

    private static DeckButton Toggle(
        string id, string label, string icon, string color, Func<ShipState, bool?> read, string on, string off, string action) =>
        new(id, s => read(s) switch
        {
            true => new(label, icon, color, on),
            false => new(label, icon, Grey, off),
            null => new(label, icon, Grey, "N/A", Dim: true),
        }, _ => action);

    private static DeckButton Moving(
        string id, string label, string icon, string color, Func<ShipState, Deploy> read, string on, string off, string action) =>
        new(id, s => read(s) switch
        {
            Deploy.Deployed => new(label, icon, color, on),
            Deploy.Retracted => new(label, icon, Grey, off),
            Deploy.Deploying or Deploy.Retracting => new(label, icon, Amber, "MOVING"),
            _ => new(label, icon, Grey, "N/A", Dim: true),
        }, _ => action);
}
