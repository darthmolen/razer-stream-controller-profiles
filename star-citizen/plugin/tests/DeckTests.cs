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

    private static ShipState Ship(VehicleMasterMode mode = VehicleMasterMode.Scm) => new() { Link = Link.Connected, InShip = true, Mode = mode };

    [Fact]
    public void Every_page_has_twelve_distinct_buttons_whose_actions_the_game_accepts()
    {
        foreach (var page in Enum.GetValues<Page>())
        {
            var buttons = Pages.For(page);
            Assert.Equal(12, buttons.Select(b => b.Id).Distinct().Count());
            foreach (var seat in Enum.GetValues<ActorOperatorMode>())
            {
                Assert.All(buttons, b => Assert.Contains(b.Action(Ship() with { Seat = seat })!, RealActions));
            }
        }
    }

    [Fact]
    public void A_button_position_shows_whatever_the_open_page_has_there()
    {
        var deck = new Deck(_ => Task.FromResult(TriggerGameActionStatus.Ok), () => { }, _ => { });
        deck.Update(Ship());
        Assert.Equal("coupled", deck.IdAt("9"));
        deck.Update(Ship(VehicleMasterMode.Navigation));
        Assert.Equal("landing", deck.IdAt("9"));
        Assert.Equal("9", deck.PositionOf("landing"));
        Assert.Null(deck.PositionOf("coupled"));
        Assert.All(new[] { "0", "13", "", null }, p => Assert.Null(deck.IdAt(p)));
    }

    [Fact]
    public void Nothing_is_sent_offline_on_foot_or_for_a_part_the_ship_lacks()
    {
        var wings = Pages.For(Page.Scm).Single(b => b.Id == "wings");
        Assert.Null(Pages.Press(wings, Ship()));
        var closed = Ship() with { Wings = VehicleComponentDeploymentState.Retracted };
        Assert.Equal("v_transform_cycle", Pages.Press(wings, closed));
        Assert.Null(Pages.Press(wings, closed with { InShip = false }));
        Assert.Null(Pages.Press(wings, closed with { Link = Link.Offline }));
    }

    [Fact]
    public void The_nav_button_warns_that_shields_are_off()
    {
        var nav = Pages.For(Page.Nav).Single(b => b.Id == "nav");
        var look = Pages.Draw(nav, Ship(VehicleMasterMode.Navigation) with { ShieldsOff = true });
        Assert.True(look.Lit);
        Assert.Equal("NO SHIELDS", look.Note);
    }

    [Fact]
    public async Task The_deck_follows_the_game_and_sends_presses_but_never_acts_by_itself()
    {
        var game = new Game { Passphrase = "right", GearTime = TimeSpan.FromMilliseconds(400) };
        var port = FreePort();
        await using var app = Game.Host(game, port);
        await app.StartAsync();
        Deck deck = null!;
        var pageChanges = 0;
        await using var client = new TelemetryClient(() => "right", s => deck.Update(s), output.WriteLine, port);
        deck = new Deck(client.TriggerAsync, () => pageChanges++, _ => { });
        client.Start();
        await Until(() => deck.LookOf("scm")!.Lit);

        game.SetMode(VehicleMasterMode.Navigation);
        await Until(() => deck.Page == Page.Nav && deck.LookOf("nav")!.Lit);
        Assert.Equal(1, pageChanges);
        Assert.Empty(game.Received);

        await deck.PressAsync("gear");
        await Until(() => deck.LookOf("gear")!.Note == "MOVING");
        await Until(() => deck.LookOf("gear")!.Note == "UP");
        await deck.PressAsync("scm");
        await Until(() => deck.Page == Page.Scm);
        await deck.PressAsync("missiles");
        await Until(() => deck.LookOf("missiles")!.Lit);
        Assert.Equal(["v_toggle_landing_system", "v_master_mode_set_scm", "v_operator_mode_cycle_forward"], game.Received);
    }

    [Fact]
    public async Task A_refused_action_shows_blocked_for_a_moment()
    {
        var deck = new Deck(_ => Task.FromResult(TriggerGameActionStatus.Filtered), () => { }, _ => { });
        deck.Update(Ship());
        var press = deck.PressAsync("ping");
        Assert.Equal("BLOCKED", deck.LookOf("ping")!.Note);
        await press;
        Assert.Equal("", deck.LookOf("ping")!.Note);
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
            Seat = ActorOperatorMode.Combat, ShieldPercent = 80, Coupled = true, GSafe = false, GimbalsLocked = true,
            Wings = VehicleComponentDeploymentState.Deploying,
        };
        var nav = Ship(VehicleMasterMode.Navigation) with
        {
            Seat = ActorOperatorMode.QuantumNavigation, ShieldsOff = true, Gear = VehicleComponentDeploymentState.Deployed,
        };
        var row = 0;
        using var sheet = new BitmapBuilder(3 * 4 * 88, 3 * 88);
        foreach (var (page, state) in new[] { (Page.Scm, scm), (Page.Nav, nav), (Page.Scm, ShipState.Offline) })
        {
            var i = 0;
            foreach (var b in Pages.For(page))
            {
                using var image = DeckImage.Draw(Pages.Draw(b, state), PluginImageSize.Width90);
                sheet.DrawImage(image, ((row * 4) + (i % 4)) * 88, i / 4 * 88);
                i++;
            }

            row++;
        }

        var file = Path.Combine(Root(), "out", "buttons.png");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, sheet.ToArray());
        Assert.True(new FileInfo(file).Length > 20_000);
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
