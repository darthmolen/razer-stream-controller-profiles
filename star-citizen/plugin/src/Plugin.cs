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

/// <summary>The deck: one folder whose twelve buttons change with the ship's master mode.</summary>
public sealed class ShipDeckFolder : PluginDynamicFolder
{
    public ShipDeckFolder()
    {
        this.DisplayName = "Ship Deck";
        this.GroupName = "Star Citizen";
    }

    private ScTelemetryDeckPlugin Owner => (ScTelemetryDeckPlugin)this.Plugin;

    public override bool Load()
    {
        this.Owner.PageChanged += this.ButtonActionNamesChanged;
        this.Owner.ButtonChanged += this.CommandImageChanged;
        return true;
    }

    public override bool Unload()
    {
        this.Owner.PageChanged -= this.ButtonActionNamesChanged;
        this.Owner.ButtonChanged -= this.CommandImageChanged;
        return true;
    }

    // All twelve touch buttons belong to the deck; the round Home button leaves the folder.
    public override PluginDynamicFolderNavigation GetNavigationArea(DeviceType deviceType) => PluginDynamicFolderNavigation.None;

    public override IEnumerable<string> GetButtonPressActionNames(DeviceType deviceType) =>
        (this.Owner.Deck?.ButtonIds ?? []).Select(this.CreateCommandName).ToArray();

    public override string? GetCommandDisplayName(string actionParameter, PluginImageSize imageSize) =>
        this.Owner.Deck?.LookOf(actionParameter)?.Label;

    public override BitmapImage? GetCommandImage(string actionParameter, PluginImageSize imageSize) =>
        this.Owner.Deck?.LookOf(actionParameter) is { } look ? DeckImage.Draw(look, imageSize) : null;

    public override BitmapImage GetButtonImage(PluginImageSize imageSize) =>
        DeckImage.Draw(new Look("SHIP DECK", "delapouite_starfighter", Pages.Cyan), imageSize);

    public override void RunCommand(string actionParameter) => _ = this.Owner.Deck?.PressAsync(actionParameter);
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
