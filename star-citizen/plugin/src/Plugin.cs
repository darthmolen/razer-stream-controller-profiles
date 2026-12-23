using Loupedeck;

namespace ScTelemetryDeck;

public sealed class ScTelemetryDeckPlugin : Plugin
{
    private TelemetryClient? client;

    public override bool UsesApplicationApiOnly => true;

    public override bool HasNoApplication => true;

    internal Deck? Deck { get; private set; }

    internal event Action? Changed;

    public override void Load()
    {
        this.client = new TelemetryClient(GamePassphrase.Find, s => this.Deck?.Update(s), m => this.Log.Info(m));
        this.Deck = new Deck(this.client.TriggerAsync, new WindowsGameKeys(), () => this.Changed?.Invoke());
        this.client.Start();
        this.Log.Info("loaded");
    }

    public override void Unload()
    {
        this.Deck?.ReleaseAll();
        this.client?.DisposeAsync().AsTask().Wait(TimeSpan.FromSeconds(5));
    }
}

/// <summary>Required by the SDK. The plugin isn't tied to an application.</summary>
public sealed class ScTelemetryDeckApplication : ClientApplication
{
    protected override string GetProcessName() => "";

    protected override string GetBundleName() => "";
}

/// <summary>Remembers what each control last drew, so only the ones that changed are drawn again.</summary>
internal sealed class Redraw(int count, Func<int, Look?> look, Action<string> draw)
{
    private readonly Look?[] shown = new Look?[count + 1];

    public void Run()
    {
        for (var n = 1; n <= count; n++)
        {
            var next = look(n);
            if (this.shown[n] != next)
            {
                this.shown[n] = next;
                draw($"{n}");
            }
        }
    }
}

/// <summary>
/// Twelve actions, one per touch button position. Each shows and presses whatever the open page has at
/// that position, so they sit directly on a normal profile page.
/// </summary>
public sealed class ShipButton : PluginDynamicCommand
{
    private const int Count = 12;
    private readonly Redraw redraw;
    private readonly HashSet<string> seen = [];
    private string? source;

    public ShipButton()
    {
        this.redraw = new(Count, this.LookAt, this.ActionImageChanged);
        for (var n = 1; n <= Count; n++)
        {
            this.AddParameter($"{n}", $"Ship Button {n}", "Star Citizen");
        }
    }

    private ScTelemetryDeckPlugin Owner => (ScTelemetryDeckPlugin)this.Plugin;

    protected override bool OnLoad()
    {
        this.Owner.Changed += this.redraw.Run;
        return true;
    }

    protected override bool OnUnload()
    {
        this.Owner.Changed -= this.redraw.Run;
        return true;
    }

    protected override string? GetCommandDisplayName(string actionParameter, PluginImageSize imageSize) =>
        int.TryParse(actionParameter, out var n) ? this.LookAt(n)?.Caption ?? " " : null;

    protected override BitmapImage? GetCommandImage(string actionParameter, PluginImageSize imageSize) =>
        int.TryParse(actionParameter, out var n) ? DeckImage.Draw(this.LookAt(n), imageSize) : null;

    protected override bool ProcessButtonEvent2(string actionParameter, DeviceButtonEvent2 buttonEvent) =>
        this.Handle("button", actionParameter, $"{buttonEvent.EventType}");

    protected override bool ProcessTouchEvent(string actionParameter, DeviceTouchEvent touchEvent) =>
        this.Handle("touch", actionParameter, $"{touchEvent.EventType}");

    // Only used by a device that reports a finished press and no press and release.
    protected override void RunCommand(string actionParameter)
    {
        if (this.source is null)
        {
            this.Down(actionParameter);
            this.Owner.Deck?.Up(actionParameter);
        }
    }

    private bool Handle(string from, string position, string kind)
    {
        if (this.seen.Add($"{from} {kind}"))
        {
            this.Log.Info($"device sends: {from} {kind}");
        }

        var down = kind is "Press" or "TouchDown" or "LongPress";
        var up = kind is "Release" or "TouchUp" or "LongRelease";
        if (!down && !up)
        {
            return false;
        }

        // One press can be reported both ways; the first kind seen is the one that counts.
        this.source ??= down ? from : null;
        if (this.source != from)
        {
            return false;
        }

        if (down)
        {
            this.Down(position);
        }
        else
        {
            this.Owner.Deck?.Up(position);
        }

        return true;
    }

    private void Down(string position)
    {
        if (this.Owner.Deck is { } deck && int.TryParse(position, out var n))
        {
            deck.Down(position, deck.ButtonAt(n));
        }
    }

    private Look? LookAt(int position) =>
        this.Owner.Deck is { } deck && deck.ButtonAt(position) is { } button ? deck.LookOf(button) : null;
}

/// <summary>The six dial clicks, numbered down the left side and then the right.</summary>
public sealed class DialClick : PluginDynamicCommand
{
    public DialClick()
    {
        for (var n = 1; n <= Pages.Dials.Count; n++)
        {
            this.AddParameter($"{n}", $"Dial Click {n}", "Star Citizen");
        }
    }

    protected override void RunCommand(string actionParameter)
    {
        if (((ScTelemetryDeckPlugin)this.Plugin).Deck is { } deck && int.TryParse(actionParameter, out var n))
        {
            deck.Down($"dial{n}", Pages.Dials[n - 1].Click);
            deck.Up($"dial{n}");
        }
    }
}

/// <summary>The six dial turns. They also draw what stands next to each dial.</summary>
public sealed class DialTurn : PluginDynamicAdjustment
{
    private readonly Redraw redraw;

    public DialTurn()
        : base(false)
    {
        this.redraw = new(Pages.Dials.Count, this.LookAt, this.ActionImageChanged);
        for (var n = 1; n <= Pages.Dials.Count; n++)
        {
            this.AddParameter($"{n}", $"Dial Turn {n}", "Star Citizen");
        }
    }

    private ScTelemetryDeckPlugin Owner => (ScTelemetryDeckPlugin)this.Plugin;

    protected override bool OnLoad()
    {
        this.Owner.Changed += this.redraw.Run;
        return true;
    }

    protected override bool OnUnload()
    {
        this.Owner.Changed -= this.redraw.Run;
        return true;
    }

    protected override void ApplyAdjustment(string actionParameter, int diff)
    {
        if (int.TryParse(actionParameter, out var n))
        {
            this.Owner.Deck?.Turn(Pages.Dials[n - 1], diff);
        }
    }

    protected override string? GetAdjustmentDisplayName(string actionParameter, PluginImageSize imageSize) =>
        int.TryParse(actionParameter, out var n) ? this.LookAt(n)?.Caption : null;

    protected override BitmapImage? GetAdjustmentImage(string actionParameter, PluginImageSize imageSize) =>
        int.TryParse(actionParameter, out var n) ? DeckImage.Draw(this.LookAt(n), imageSize) : null;

    private Look? LookAt(int dial) => this.Owner.Deck?.LookOf(Pages.Dials[dial - 1].Click);
}

/// <summary>The round buttons 1 to 7: home, the mode's main page, and its extra pages.</summary>
public sealed class PageButton : PluginDynamicCommand
{
    public PageButton()
    {
        for (var n = Deck.Home; n <= Deck.LastPage; n++)
        {
            this.AddParameter($"{n}", $"Page {n}", "Star Citizen");
        }
    }

    protected override void RunCommand(string actionParameter)
    {
        if (int.TryParse(actionParameter, out var n))
        {
            ((ScTelemetryDeckPlugin)this.Plugin).Deck?.OpenNumber(n);
        }
    }
}

internal static class DeckImage
{
    public static BitmapImage Draw(Look? look, PluginImageSize imageSize)
    {
        using var builder = new BitmapBuilder(imageSize);
        if (look is null)
        {
            builder.Clear(BitmapColor.Black);
            return builder.ToImage();
        }

        using var art = BitmapImage.FromSvg(ButtonArt.Svg(look));
        builder.DrawImage(art, 0, 0, builder.Width, builder.Height);
        return builder.ToImage();
    }
}
