using System.Net;
using System.Net.Sockets;
using System.Runtime.Loader;
using FakeGame;
using Loupedeck;
using Sc.Game.Telemetry.V1;
using ScTelemetryDeck;
using Xunit;
using Xunit.Abstractions;
using Page = ScTelemetryDeck.Page;

namespace Tests;

public sealed class DeckTests(ITestOutputHelper output)
{
    private static readonly HashSet<string> RealActions = File.ReadAllLines(Path.Combine(Root(), "tests", "live-actions.txt")).ToHashSet();

    private static readonly ShipState OnFoot = new() { Link = Link.Connected, OnFoot = true };

    private static ShipState Ship(VehicleMasterMode mode = VehicleMasterMode.Scm) => new() { Link = Link.Connected, InShip = true, Mode = mode };

    [Fact]
    public void Pages_fit_the_device_and_send_only_actions_the_game_accepts()
    {
        foreach (var page in Enum.GetValues<Page>())
        {
            var number = page == Page.Home ? Deck.Home : Deck.Main;
            var buttons = Pages.For(page, number).OfType<DeckButton>().ToList();
            Assert.InRange(Pages.For(page, number).Count, 1, 12);
            Assert.Equal(buttons.Count, buttons.Select(b => b.Id).Distinct().Count());
        }

        foreach (var seat in Enum.GetValues<ActorOperatorMode>())
        {
            Assert.All(Pages.Every, b => Assert.True(b.Action is null || RealActions.Contains(b.Action(Ship() with { Seat = seat })!), b.Id));
        }

        Assert.All(Pages.Every, b => Assert.True(b.Action is not null || b.Opens is not null || b.Key is not null || b.Look(Ship()).Note == "NO KEY", b.Id));
        Assert.All(Pages.Dials.SelectMany(d => new[] { d.Up, d.Down }).OfType<string>(), a => Assert.Contains(a, RealActions));
        Assert.Equal(6, Pages.Dials.Count);
    }

    [Fact]
    public void The_page_follows_the_game_but_a_page_opened_by_hand_stays()
    {
        var rig = new Rig();
        Assert.Equal(Page.Home, rig.Deck.Page);
        rig.Deck.Update(OnFoot);
        Assert.Equal(Page.OnFoot, rig.Deck.Page);
        rig.Deck.Update(Ship());
        Assert.Equal(Page.Scm, rig.Deck.Page);

        rig.Tap(Dial("systems"));
        Assert.Equal(Page.Systems, rig.Deck.Page);
        rig.Deck.Update(Ship() with { Gear = VehicleComponentDeploymentState.Deployed });
        Assert.Equal(Page.Systems, rig.Deck.Page);
        rig.Tap(Dial("systems"));
        Assert.Equal(Page.Scm, rig.Deck.Page);

        rig.Deck.OpenNumber(3);
        rig.Deck.Update(Ship() with { Seat = ActorOperatorMode.Scanning });
        Assert.Equal(3, rig.Deck.Number);
        rig.Deck.Update(Ship() with { Seat = ActorOperatorMode.Mining });
        Assert.Equal((Page.Mining, Deck.Main), (rig.Deck.Page, rig.Deck.Number));
        rig.Deck.Update(Ship(VehicleMasterMode.Navigation) with { Seat = ActorOperatorMode.QuantumNavigation });
        Assert.Equal(Page.Nav, rig.Deck.Page);

        rig.Deck.OpenNumber(Deck.Home);
        Assert.Equal(["go-foot", "go-flight", "go-salvage"], Enumerable.Range(1, 12).Select(rig.Deck.ButtonAt).OfType<DeckButton>().Select(b => b.Id));
        rig.Tap(Button(Page.Home, "go-flight"));
        Assert.Equal(Page.Nav, rig.Deck.Page);
        Assert.Empty(rig.Sent);
    }

    [Fact]
    public void Nothing_is_sent_offline_without_a_ship_or_for_a_part_the_ship_lacks()
    {
        var rig = new Rig();
        var gear = Button(Page.Scm, "gear");
        foreach (var state in new[] { ShipState.Offline, OnFoot, Ship() })
        {
            rig.Deck.Update(state);
            rig.Tap(gear);
        }

        Assert.Empty(rig.Sent);
        rig.Deck.Update(Ship() with { Gear = VehicleComponentDeploymentState.Deployed });
        rig.Tap(gear);
        Assert.Equal(["v_toggle_landing_system"], rig.Sent);
    }

    [Fact]
    public void A_key_goes_down_and_up_with_the_finger_even_if_the_page_changes()
    {
        var rig = new Rig();
        rig.Deck.Update(OnFoot);
        rig.Deck.Down("1", rig.Deck.ButtonAt(1));
        rig.Deck.Down("1", rig.Deck.ButtonAt(1));
        Assert.Equal(["down R"], rig.Keys.Log);
        rig.Deck.Update(Ship());
        rig.Deck.Up("1");
        rig.Deck.Up("1");
        Assert.Equal(["down R", "up R"], rig.Keys.Log);

        rig.Deck.Down("2", Button(Page.OnFoot, "primary"));
        rig.Deck.ReleaseAll();
        Assert.Equal(["down R", "up R", "down 1", "up 1"], rig.Keys.Log);
        Assert.Empty(rig.Sent);
    }

    [Fact]
    public async Task Holding_quantum_presses_the_jump_key_and_a_tap_sends_the_action()
    {
        var rig = new Rig();
        rig.Deck.Update(Ship(VehicleMasterMode.Navigation) with { Seat = ActorOperatorMode.Combat });
        var quantum = Button(Page.Nav, "quantum");
        rig.Tap(quantum);
        Assert.Equal(["v_set_quantum_mode"], rig.Sent);

        // The jump is the left mouse button, which would fire the guns in any other seat mode.
        rig.Deck.Down("1", quantum);
        await Task.Delay(300);
        rig.Deck.Up("1");
        Assert.Empty(rig.Keys.Log);
        rig.Sent.Clear();
        rig.Deck.Update(Ship(VehicleMasterMode.Navigation) with { Seat = ActorOperatorMode.QuantumNavigation });
        rig.Deck.Down("1", quantum);
        await Until(() => rig.Keys.Log.Count == 1);
        rig.Deck.Up("1");
        Assert.Equal(["down left mouse", "up left mouse"], rig.Keys.Log);
        Assert.Empty(rig.Sent);
    }

    [Fact]
    public async Task Dumping_cargo_needs_a_hold()
    {
        var rig = new Rig();
        rig.Deck.Update(Ship() with { Seat = ActorOperatorMode.Mining });
        var dump = Button(Page.Mining, "jettison");
        rig.Tap(dump);
        await Task.Delay(200);
        Assert.Empty(rig.Sent);
        rig.Deck.Down("1", dump);
        await Until(() => rig.Sent.Count == 1);
        rig.Deck.Up("1");
        Assert.Equal(["v_jettison_volatile_cargo"], rig.Sent);
    }

    [Fact]
    public async Task Dials_turn_only_in_their_own_mode_and_a_fast_spin_is_capped()
    {
        var rig = new Rig();
        rig.Deck.Update(Ship());
        rig.Deck.Turn(Dials("mining"), 2);
        rig.Deck.Turn(Dials("salvage"), 2);
        Assert.Empty(rig.Keys.Log);
        rig.Deck.Update(Ship() with { Seat = ActorOperatorMode.Mining });
        rig.Deck.Turn(Dials("mining"), -40);
        Assert.Equal(["wheel -5"], rig.Keys.Log);
        rig.Deck.Update(Ship() with { Seat = ActorOperatorMode.Salvage });
        rig.Deck.Turn(Dials("salvage"), 2);
        await Until(() => rig.Sent.Count == 2);
        rig.Deck.Turn(Dials("salvage"), -1);
        await Until(() => rig.Sent.Count == 3);
        Assert.Equal(["v_salvage_increase_beam_spacing", "v_salvage_increase_beam_spacing", "v_salvage_decrease_beam_spacing"], rig.Sent);
    }

    [Fact]
    public void The_nav_dial_warns_that_shields_are_off()
    {
        var rig = new Rig();
        rig.Deck.Update(Ship(VehicleMasterMode.Navigation) with { ShieldsOff = true });
        var look = rig.Deck.LookOf(Dial("nav"));
        Assert.True(look.Lit);
        Assert.Equal("NO SHIELDS", look.Caption);
    }

    [Fact]
    public async Task The_deck_follows_the_game_and_sends_presses_but_never_acts_by_itself()
    {
        var game = new Game { Passphrase = "right", GearTime = TimeSpan.FromMilliseconds(400) };
        var port = FreePort();
        await using var app = Game.Host(game, port);
        await app.StartAsync();
        Deck deck = null!;
        await using var client = new TelemetryClient(() => "right", s => deck.Update(s), output.WriteLine, port);
        deck = new Deck(client.TriggerAsync, new FakeKeys(), () => { });
        client.Start();
        await Until(() => deck.Page == Page.Scm && deck.LookOf(Dial("scm")).Lit);
        game.SetOnFoot(true);
        await Until(() => deck.Page == Page.OnFoot);
        game.SetOnFoot(false);
        await Until(() => deck.Page == Page.Scm);
        game.SetMode(VehicleMasterMode.Navigation);
        await Until(() => deck.Page == Page.Nav);
        Assert.Empty(game.Received);

        var gear = Button(Page.Nav, "gear");
        Tap(deck, gear);
        await Until(() => deck.LookOf(gear).Caption == "MOVING");
        await Until(() => deck.LookOf(gear).Caption == "GEAR UP");
        Tap(deck, Dial("salvage"));
        await Until(() => deck.Page == Page.Salvage);
        Tap(deck, Dial("scm"));
        await Until(() => deck.Page == Page.Scm);
        Assert.Equal(["v_toggle_landing_system", "v_set_salvage_mode", "v_master_mode_set_scm"], game.Received);
    }

    [Fact]
    public async Task A_refused_action_or_key_shows_blocked_for_a_moment()
    {
        var keys = new FakeKeys { Works = false };
        var deck = new Deck(_ => Task.FromResult(TriggerGameActionStatus.Filtered), keys, () => { });
        deck.Update(Ship());
        foreach (var button in new[] { Button(Page.Scm, "ping"), Button(Page.OnFoot, "reload") })
        {
            Tap(deck, button);
            Assert.Equal("BLOCKED", deck.LookOf(button).Caption);
            await Until(() => deck.LookOf(button).Caption == button.Look(Ship()).Label);
        }

        Assert.Empty(keys.Log);
    }

    [Fact]
    public async Task It_reports_a_wrong_passphrase_and_recovers_when_the_game_starts_late()
    {
        var port = FreePort();
        var secret = "wrong";
        ShipState state = ShipState.Offline;
        await using var client = new TelemetryClient(() => secret, s => state = s, output.WriteLine, port);
        client.Start();
        await Task.Delay(500);
        await using var app = Game.Host(new Game { Passphrase = "right" }, port);
        await app.StartAsync();
        await Until(() => state.Link == Link.WrongPassphrase);
        secret = "right";
        await Until(() => state.Link == Link.Connected);
        await app.StopAsync(new CancellationToken(true));
        await Until(() => state.Link == Link.Offline);
    }

    [Fact]
    public void The_passphrase_comes_from_the_newest_profile_that_has_one()
    {
        var root = Directory.CreateTempSubdirectory().FullName;
        Assert.Null(GamePassphrase.FindIn([root]));
        Write("0", "<Attr name=\"GameTelemetryPassphrase\" value=\"a&amp;b\"/>");
        Write("1", "<Attr name=\"Other\" value=\"x\"/>");
        Assert.Equal("a&b", GamePassphrase.FindIn([root]));
        Directory.Delete(root, true);

        void Write(string client, string row)
        {
            var dir = Directory.CreateDirectory(Path.Combine(root, "user", "client", client, "Profiles", "default"));
            File.WriteAllText(Path.Combine(dir.FullName, "attributes.xml"), $"<Attributes>{row}</Attributes>");
        }
    }

    [Fact]
    public void Buttons_render_through_the_installed_Loupedeck_library()
    {
        const string logi = @"C:\Program Files\Logi\LogiPluginService\";
        Environment.SetEnvironmentVariable("PATH", logi + ";" + Environment.GetEnvironmentVariable("PATH"));
        AssemblyLoadContext.Default.Resolving += (c, n) =>
            File.Exists(logi + n.Name + ".dll") ? c.LoadFromAssemblyPath(logi + n.Name + ".dll") : null;
        Render();
    }

    private static void Render()
    {
        var scm = Ship() with
        {
            Seat = ActorOperatorMode.Combat, Coupled = true, GimbalsLocked = true, Staggered = false, Lights = true, ShieldPower = true,
            Limiter = false, Gear = VehicleComponentDeploymentState.Deployed, Vtol = VehicleComponentDeploymentState.Retracted,
        };
        var views = Enum.GetValues<Page>().Select(p => Pages.For(p, p == Page.Home ? Deck.Home : Deck.Main))
            .Append(Pages.Dials.Select(d => (DeckButton?)d.Click).ToList()).ToList();
        using var sheet = new BitmapBuilder(4 * 4 * 92, 2 * 3 * 92);
        for (var v = 0; v < views.Count; v++)
        {
            for (var i = 0; i < 12; i++)
            {
                var look = views[v].ElementAtOrDefault(i) is { } b ? Pages.Draw(b, scm) : null;
                using var image = DeckImage.Draw(look, PluginImageSize.Width90);
                sheet.DrawImage(image, ((v % 4 * 4) + (i % 4)) * 92, ((v / 4 * 3) + (i / 4)) * 92);
            }
        }

        var file = Path.Combine(Root(), "out", "buttons.png");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, sheet.ToArray());
        Assert.True(new FileInfo(file).Length > 20_000);
    }

    private static DeckButton Button(Page page, string id) =>
        Pages.For(page, page == Page.Home ? Deck.Home : Deck.Main).OfType<DeckButton>().Single(b => b.Id == id);

    private static Dial Dials(string id) => Pages.Dials.Single(d => d.Click.Id == id);

    private static DeckButton Dial(string id) => Dials(id).Click;

    private static void Tap(Deck deck, DeckButton button)
    {
        deck.Down("test", button);
        deck.Up("test");
    }

    private sealed class FakeKeys : IGameKeys
    {
        public bool Works { get; init; } = true;

        public List<string> Log { get; } = [];

        public bool Down(GameKey key) => this.Add($"down {key.Name}");

        public void Up(GameKey key) => this.Add($"up {key.Name}");

        public bool Wheel(int clicks) => this.Add($"wheel {clicks}");

        private bool Add(string entry)
        {
            if (this.Works)
            {
                this.Log.Add(entry);
            }

            return this.Works;
        }
    }

    private sealed class Rig
    {
        public Rig() => this.Deck = new(
            a =>
            {
                lock (this.Sent)
                {
                    this.Sent.Add(a);
                }

                return Task.FromResult(TriggerGameActionStatus.Ok);
            },
            this.Keys,
            () => { }) { HoldTime = TimeSpan.FromMilliseconds(100) };

        public Deck Deck { get; }

        public FakeKeys Keys { get; } = new();

        public List<string> Sent { get; } = [];

        public void Tap(DeckButton button) => DeckTests.Tap(this.Deck, button);
    }

    private static async Task Until(Func<bool> done)
    {
        for (var i = 0; i < 200; i++)
        {
            if (done())
            {
                return;
            }

            await Task.Delay(50);
        }

        Assert.Fail("It didn't happen within ten seconds.");
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(dir!.FullName, "proto")))
        {
            dir = dir.Parent;
        }

        return dir.FullName;
    }
}
