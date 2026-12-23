using Sc.Game.Telemetry.V1;
using Deploy = Sc.Game.Telemetry.V1.VehicleComponentDeploymentState;

namespace ScTelemetryDeck;

public enum Page { Home, OnFoot, Scm, Nav, Mining, Salvage, Systems }

/// <summary>How one button looks right now. The note, when there is one, replaces the label.</summary>
public sealed record Look(string Label, string Icon, string Color, string Note = "", bool Lit = false, bool Dim = false)
{
    public string Caption => this.Note.Length > 0 ? this.Note : this.Label;
}

/// <summary>One button: how it looks in a state, and the one thing a press does.</summary>
public sealed record DeckButton(string Id, Func<ShipState, Look> Look)
{
    /// <summary>The game action a press sends.</summary>
    public Func<ShipState, string?>? Action { get; init; }

    /// <summary>Send the action only after the button is held, for actions that hurt by accident.</summary>
    public bool HoldToSend { get; init; }

    /// <summary>A key that goes down and up with the finger, so the game sees a tap or a hold.</summary>
    public GameKey? Key { get; init; }

    /// <summary>A key that goes down once the button is held; a short press sends the action instead.</summary>
    public GameKey? HoldKey { get; init; }

    /// <summary>The only seat mode in which <see cref="HoldKey"/> is pressed.</summary>
    public ActorOperatorMode HoldSeat { get; init; }

    /// <summary>The page a press opens. Nothing is sent to the game.</summary>
    public Func<ShipState, Page>? Opens { get; init; }

    /// <summary>Works on foot too, not only at a ship's controls.</summary>
    public bool Anywhere { get; init; }
}

/// <summary>One dial: its click, and what a turn does while the seat is in <see cref="TurnSeat"/>.</summary>
public sealed record Dial(DeckButton Click, ActorOperatorMode TurnSeat = default, string? Up = null, string? Down = null, bool Wheel = false);

public static class Pages
{
    public const string Red = "#F0594E", Cyan = "#5CC8E8", Amber = "#F2A93B", Green = "#7BD88F", Violet = "#B79CF2", Grey = "#5A6570";

    /// <summary>Left dials from top to bottom, then right dials.</summary>
    public static readonly IReadOnlyList<Dial> Dials =
    [
        new(Send("scm", "SCM", "delapouite_starfighter", Red, "v_master_mode_set_scm") with
        {
            Look = s => new("SCM", "delapouite_starfighter", Red, s.Mode == VehicleMasterMode.Stealth ? "STEALTH" : "", IsScm(s)),
        }),
        new(Send("nav", "NAV", "lorc_ringed-planet", Cyan, "v_master_mode_set_nav") with
        {
            Look = s => new("NAV", "lorc_ringed-planet", Cyan, IsNav(s) && s.ShieldsOff ? "NO SHIELDS" : "", IsNav(s)),
        }),
        new(Seat("scan", "SCAN", "delapouite_radar-cross-section", Violet, ActorOperatorMode.Scanning, "v_set_scan_mode"),
            ActorOperatorMode.Scanning, "v_inc_scan_focus_level", "v_dec_scan_focus_level"),
        new(Seat("mining", "MINING", "lorc_mining", Amber, ActorOperatorMode.Mining, "v_set_mining_mode"),
            ActorOperatorMode.Mining, Wheel: true),
        new(Seat("salvage", "SALVAGE", "sbed_circular-saw", Green, ActorOperatorMode.Salvage, "v_set_salvage_mode"),
            ActorOperatorMode.Salvage, "v_salvage_increase_beam_spacing", "v_salvage_decrease_beam_spacing"),
        new(new("systems", _ => new("SYSTEMS", "delapouite_spaceship", Violet)) { Opens = _ => Page.Systems, Anywhere = true }),
    ];

    private static readonly DeckButton?[] None = [];

    private static readonly Dictionary<(Page Page, int Number), DeckButton?[]> All = new()
    {
        [(Page.Home, 1)] =
        [
            null, null, null, null,
            Open("go-foot", "ON FOOT", "delapouite_astronaut-helmet", Violet, _ => Page.OnFoot),
            Open("go-flight", "FLIGHT", "delapouite_starfighter", Red, s => IsNav(s) ? Page.Nav : Page.Scm),
            Open("go-salvage", "SALVAGE", "sbed_circular-saw", Green, _ => Page.Salvage),
        ],
        [(Page.Scm, 2)] =
        [
            Seat("guns", "GUNS", "lorc_bullets", Red, ActorOperatorMode.Combat, "v_set_guns_mode"),
            // The game lists no "missiles" action, so this steps the seat mode once; a second press returns to guns.
            new("missiles", s => new("MISSILES", "lorc_missile-swarm", Red, Lit: s.Seat == ActorOperatorMode.Missile))
            {
                Action = s => s.Seat == ActorOperatorMode.Missile ? "v_set_guns_mode" : "v_operator_mode_cycle_forward",
            },
            Toggle("gimbal", "GIMBAL", "delapouite_convergence-target", Red, s => !s.GimbalsLocked, "v_weapon_gimbals_state_toggle"),
            Ping(Red),
            Gear(Red), Landing(Red), Vtol(Red), Lights(Red),
            Coupled(Red),
            Toggle("stagger", "STAGGER", "sbed_chaingun", Red, s => s.Staggered, "v_weapon_staggered_fire_toggle"),
            Limiter(Red), Shields(Red),
        ],
        [(Page.Scm, 3)] = [KeyPress("hostile", "HOSTILE", "lorc_laser-precision", Red, GameKeys.TargetHostile)],
        [(Page.Nav, 2)] =
        [
            Seat("quantum", "QUANTUM", "lorc_rocket-flight", Cyan, ActorOperatorMode.QuantumNavigation, "v_set_quantum_mode") with
            {
                HoldKey = GameKeys.Jump, HoldSeat = ActorOperatorMode.QuantumNavigation,
            },
            Send("starmap", "STAR MAP", "lorc_compass", Cyan, "v_starmap"), Ping(Cyan), Docking(Cyan),
            Gear(Cyan), Landing(Cyan), Vtol(Cyan), Lights(Cyan),
            Coupled(Cyan),
            Toggle("proximity", "PROXIMITY", "delapouite_barrier", Cyan, s => s.Proximity, "v_ifcs_proximity_assist_toggle"),
            Limiter(Cyan),
        ],
        [(Page.Mining, 2)] =
        [
            Send("laser", "LASER", "lorc_laser-blast", Amber, "v_toggle_mining_laser_type"),
            Send("consumable1", "CONSUM. 1", "lorc_crystal-cluster", Amber, "v_mining_use_consumable1"),
            Send("consumable2", "CONSUM. 2", "lorc_crystal-cluster", Amber, "v_mining_use_consumable2"),
            Send("consumable3", "CONSUM. 3", "lorc_crystal-cluster", Amber, "v_mining_use_consumable3"),
            Send("module", "MODULE", "lorc_microchip", Amber, "v_mining_use_permanent_modifier"),
            Ping(Amber), Gear(Amber), Lights(Amber),
            Coupled(Amber), Limiter(Amber),
            Send("jettison", "HOLD: DUMP", "delapouite_cargo-crate", Red, "v_jettison_volatile_cargo") with { HoldToSend = true },
        ],
        [(Page.Salvage, 2)] =
        [
            Send("left", "LEFT", "lorc_laser-sparks", Green, "v_salvage_focus_left"),
            Send("right", "RIGHT", "lorc_laser-sparks", Green, "v_salvage_focus_right"),
            Send("heads", "ALL HEADS", "delapouite_laser-turret", Green, "v_salvage_focus_all_heads"),
            Send("salvagegimbal", "GIMBAL", "delapouite_convergence-target", Green, "v_salvage_toggle_gimbal_mode"),
            Send("fracture", "FRACTURE", "lorc_earth-crack", Green, "v_salvage_focus_fracture"),
            Send("disintegrate", "DISINTEG.", "delapouite_melting-metal", Green, "v_salvage_focus_disintegrate"),
            Send("axis", "BEAM AXIS", "delapouite_expand", Green, "v_salvage_toggle_beam_spacing_axis"),
            Send("recenter", "RE-CENTER", "lorc_laser-precision", Green, "v_salvage_reset_gimbal"),
            Send("modleft", "MOD LEFT", "lorc_microchip", Green, "v_salvage_cycle_modifiers_left"),
            Send("modright", "MOD RIGHT", "lorc_microchip", Green, "v_salvage_cycle_modifiers_right"),
            Send("modstruct", "MOD STRUC", "lorc_microchip", Green, "v_salvage_cycle_modifiers_structural"),
            Lights(Green),
        ],
        [(Page.OnFoot, 2)] =
        [
            KeyPress("reload", "RELOAD", "delapouite_machine-gun-magazine", Red, GameKeys.Reload),
            KeyPress("primary", "PRIMARY", "skoll_machine-gun", Red, GameKeys.Primary),
            KeyPress("secondary", "SECONDARY", "skoll_winchester-rifle", Red, GameKeys.Secondary),
            KeyPress("sidearm", "SIDEARM", "skoll_glock", Red, GameKeys.Sidearm),
            KeyPress("medpen", "MEDPEN", "lorc_syringe", Green, GameKeys.Medpen),
            KeyPress("grenade", "GRENADE", "lorc_grenade", Red, GameKeys.Grenade),
            KeyPress("multitool", "MULTITOOL", "delapouite_toolbox", Amber, GameKeys.MultiTool),
            OnFoot("flashlight", "LIGHT", "delapouite_flashlight", "toggle_flashlight"),
            OnFoot("helmet", "HELMET", "delapouite_astronaut-helmet", "toggleEquipHelmet"),
            OnFoot("visor", "VISOR", "delapouite_full-motorcycle-helmet", "visor_wipe"),
            OnFoot("inventory", "INVENTORY", "delapouite_backpack", "pc_pit_inventory"),
            OnFoot("mobiglas", "MOBIGLAS", "delapouite_smartphone", "mobiglas"),
        ],
        [(Page.Systems, 2)] =
        [
            Send("ready", "READY", "delapouite_starfighter", Violet, "v_flightready"),
            Toggle("power", "POWER", "lorc_power-lightning", Violet, s => s.Power, "v_power_toggle"),
            Shields(Violet),
            Toggle("thrusters", "THRUSTERS", "delapouite_rocket-thruster", Violet, s => s.Thrusters, "v_power_toggle_thrusters"),
            Toggle("weapons", "WEAPONS", "lorc_bullets", Violet, s => s.Weapons, "v_power_toggle_weapons"),
            Lights(Violet),
            Named("doors", "DOORS", "delapouite_exit-door", Violet, s => s.DoorsOpen, "OPEN", "CLOSED", "v_toggle_all_doors"),
            Named("doorlocks", "LOCKS", "lorc_padlock", Violet, s => s.DoorsLocked, "LOCKED", "UNLOCKED", "v_toggle_all_doorlocks"),
            Landing(Violet), Gear(Violet), Vtol(Violet), Docking(Violet),
        ],
    };

    public static IEnumerable<DeckButton> Every => All.Values.SelectMany(p => p).OfType<DeckButton>().Concat(Dials.Select(d => d.Click));

    public static IReadOnlyList<DeckButton?> For(Page page, int number) => All.GetValueOrDefault((page, number), None);

    /// <summary>The page the game's own state calls for, or null when it calls for none.</summary>
    public static Page? Wanted(ShipState s) => s switch
    {
        { Link: not Link.Connected } => null,
        { OnFoot: true } => Page.OnFoot,
        { InShip: false } => null,
        { Seat: ActorOperatorMode.Mining } => Page.Mining,
        { Seat: ActorOperatorMode.Salvage } => Page.Salvage,
        _ => IsNav(s) ? Page.Nav : IsScm(s) ? Page.Scm : null,
    };

    /// <summary>The look to draw: greyed when a press would do nothing.</summary>
    public static Look Draw(DeckButton button, ShipState state)
    {
        var look = button.Look(state);
        if (button.Opens is not null || (state.Link == Link.Connected && (button.Anywhere || state.InShip)))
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

    private static bool IsScm(ShipState s) => s.Mode is VehicleMasterMode.Scm or VehicleMasterMode.Stealth;

    private static bool IsNav(ShipState s) => s.Mode == VehicleMasterMode.Navigation;

    private static DeckButton Send(string id, string label, string icon, string color, string action) =>
        new(id, _ => new(label, icon, color)) { Action = _ => action };

    private static DeckButton OnFoot(string id, string label, string icon, string action) =>
        Send(id, label, icon, Violet, action) with { Anywhere = true };

    private static DeckButton Open(string id, string label, string icon, string color, Func<ShipState, Page> page) =>
        new(id, _ => new(label, icon, color)) { Opens = page, Anywhere = true };

    private static DeckButton KeyPress(string id, string label, string icon, string color, GameKey? key) =>
        new(id, _ => key is null ? new(label, icon, Grey, "NO KEY", Dim: true) : new(label, icon, color)) { Key = key, Anywhere = true };

    private static DeckButton Seat(string id, string label, string icon, string color, ActorOperatorMode mode, string action) =>
        Send(id, label, icon, color, action) with { Look = s => new(label, icon, color, Lit: s.Seat == mode) };

    private static DeckButton Ping(string color) => Send("ping", "PING", "lorc_radar-sweep", color, "v_invoke_ping");

    private static DeckButton Landing(string color) => Send("landing", "LANDING", "delapouite_control-tower", color, "v_atc_request");

    private static DeckButton Docking(string color) => Send("docking", "DOCKING", "lorc_magnet", color, "v_toggle_docking_request");

    private static DeckButton Gear(string color) =>
        Moving("gear", "GEAR", "lorc_anchor", color, s => s.Gear, "DOWN", "UP", "v_toggle_landing_system");

    private static DeckButton Vtol(string color) =>
        Moving("vtol", "VTOL", "delapouite_plane-wing", color, s => s.Vtol, "ON", "OFF", "v_vtol_toggle");

    private static DeckButton Lights(string color) => Toggle("lights", "LIGHTS", "delapouite_fog-light", color, s => s.Lights, "v_lights");

    private static DeckButton Coupled(string color) =>
        Named("coupled", "COUPLED", "lorc_cog-lock", color, s => s.Coupled, "COUPLED", "DECOUPLED", "v_ifcs_vector_decoupling_toggle");

    private static DeckButton Limiter(string color) =>
        Toggle("limiter", "LIMITER", "delapouite_speedometer", color, s => s.Limiter, "v_ifcs_speed_limiter_toggle");

    private static DeckButton Shields(string color) =>
        Toggle("shields", "SHIELDS", "lorc_energy-shield", color, s => s.ShieldPower, "v_power_toggle_shields");

    /// <summary>On is in color, off is grey; a part the ship lacks says N/A.</summary>
    private static DeckButton Toggle(string id, string label, string icon, string color, Func<ShipState, bool?> read, string action) =>
        Named(id, label, icon, color, read, label, label, action);

    private static DeckButton Named(
        string id, string label, string icon, string color, Func<ShipState, bool?> read, string on, string off, string action) =>
        Send(id, label, icon, color, action) with
        {
            Look = s => read(s) switch
            {
                true => new(on, icon, color),
                false => new(off, icon, Grey),
                null => new(label, icon, Grey, $"{label} N/A", Dim: true),
            },
        };

    private static DeckButton Moving(
        string id, string label, string icon, string color, Func<ShipState, Deploy> read, string on, string off, string action) =>
        Send(id, label, icon, color, action) with
        {
            Look = s => read(s) switch
            {
                Deploy.Deployed => new($"{label} {on}", icon, color),
                Deploy.Retracted => new($"{label} {off}", icon, Grey),
                Deploy.Deploying or Deploy.Retracting => new(label, icon, Amber, "MOVING"),
                _ => new(label, icon, Grey, $"{label} N/A", Dim: true),
            },
        };
}
