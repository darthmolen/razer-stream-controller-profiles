using Loupedeck;

namespace ScTelemetryDeck;

public sealed class ScTelemetryDeckPlugin : Plugin
{
    private TelemetryClient? client;

    public override bool UsesApplicationApiOnly => true;

    public override bool HasNoApplication => true;

    internal Deck? Deck { get; private set; }

    internal event Action? PageChanged;

    internal event Action<string>? ButtonChanged;

    public override void Load()
    {
        this.client = new TelemetryClient(GamePassphrase.Find, s => this.Deck?.Update(s), m => this.Log.Info(m));
        this.Deck = new Deck(this.client.TriggerAsync, () => this.PageChanged?.Invoke(), id => this.ButtonChanged?.Invoke(id));
        this.client.Start();
        this.Log.Info("loaded");
    }

    public override void Unload() => this.client?.DisposeAsync().AsTask().Wait(TimeSpan.FromSeconds(5));
}

/// <summary>Required by the SDK. The plugin isn't tied to an application.</summary>
public sealed class ScTelemetryDeckApplication : ClientApplication
{
    protected override string GetProcessName() => "";

    protected override string GetBundleName() => "";
}

/// <summary>
/// Twelve actions, one per button position. Each shows and presses whatever the open page has at that
/// position, so they sit directly on a normal profile page.
/// </summary>
public sealed class ShipButton : PluginDynamicCommand
{
    private const int Count = 12;

    public ShipButton()
    {
        for (var n = 1; n <= Count; n++)
        {
            this.AddParameter($"{n}", $"Ship Button {n}", "Star Citizen");
        }
    }

    private ScTelemetryDeckPlugin Owner => (ScTelemetryDeckPlugin)this.Plugin;

    protected override bool OnLoad()
    {
        this.Owner.PageChanged += this.RedrawAll;
        this.Owner.ButtonChanged += this.Redraw;
        return true;
    }

    protected override bool OnUnload()
    {
        this.Owner.PageChanged -= this.RedrawAll;
        this.Owner.ButtonChanged -= this.Redraw;
        return true;
    }

    protected override string? GetCommandDisplayName(string actionParameter, PluginImageSize imageSize) =>
        this.LookAt(actionParameter)?.Label;

    protected override BitmapImage? GetCommandImage(string actionParameter, PluginImageSize imageSize) =>
        this.LookAt(actionParameter) is { } look ? DeckImage.Draw(look, imageSize) : null;

    protected override void RunCommand(string actionParameter)
    {
        if (this.Owner.Deck is { } deck && deck.IdAt(actionParameter) is { } id)
        {
            _ = deck.PressAsync(id);
        }
    }

    private Look? LookAt(string position) =>
        this.Owner.Deck is { } deck && deck.IdAt(position) is { } id ? deck.LookOf(id) : null;

    private void Redraw(string id)
    {
        if (this.Owner.Deck?.PositionOf(id) is { } position)
        {
            this.ActionImageChanged(position);
        }
    }

    private void RedrawAll()
    {
        for (var n = 1; n <= Count; n++)
        {
            this.ActionImageChanged($"{n}");
        }
    }
}

internal static class DeckImage
{
    public static BitmapImage Draw(Look look, PluginImageSize imageSize)
    {
        using var builder = new BitmapBuilder(imageSize);
        using var art = BitmapImage.FromSvg(ButtonArt.Svg(look));
        builder.DrawImage(art, 0, 0, builder.Width, builder.Height);
        return builder.ToImage();
    }
}
