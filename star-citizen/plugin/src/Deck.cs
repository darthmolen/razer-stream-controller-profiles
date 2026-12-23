using System.Collections.Concurrent;
using Sc.Game.Telemetry.V1;

namespace ScTelemetryDeck;

/// <summary>The open page, what each button shows, and what a press does. Knows nothing about the device.</summary>
public sealed class Deck(Func<string, Task<TriggerGameActionStatus>> trigger, Action pageChanged, Action<string> buttonChanged)
{
    private static readonly TimeSpan NoticeTime = TimeSpan.FromSeconds(1.5);
    private readonly ConcurrentDictionary<string, string> notices = new();
    private volatile ShipState state = ShipState.Offline;

    public Page Page { get; private set; } = Page.Scm;

    public IEnumerable<string> ButtonIds => Pages.For(this.Page).Select(b => b.Id);

    /// <summary>The button at a position on the open page, counted from "1" at the top left.</summary>
    public string? IdAt(string? position) =>
        int.TryParse(position, out var n) ? this.ButtonIds.ElementAtOrDefault(n - 1) : null;

    public string? PositionOf(string id)
    {
        var index = this.ButtonIds.ToList().IndexOf(id);
        return index < 0 ? null : $"{index + 1}";
    }

    public Look? LookOf(string id)
    {
        if (this.Find(id) is not { } button)
        {
            return null;
        }

        var look = Pages.Draw(button, this.state);
        return this.notices.TryGetValue(id, out var notice) ? look with { Note = notice } : look;
    }

    public void Update(ShipState next)
    {
        var before = this.ButtonIds.ToDictionary(id => id, this.LookOf);
        var modeChanged = next.Mode != this.state.Mode;
        this.state = next;
        var page = modeChanged ? Pages.Follow(next, this.Page) : this.Page;
        if (page != this.Page)
        {
            this.Page = page;
            pageChanged();
            return;
        }

        foreach (var (id, look) in before)
        {
            if (look != this.LookOf(id))
            {
                buttonChanged(id);
            }
        }
    }

    public async Task PressAsync(string id)
    {
        if (this.Find(id) is not { } button)
        {
            return;
        }

        if (Pages.Press(button, this.state) is { } action)
        {
            if (await trigger(action) != TriggerGameActionStatus.Ok)
            {
                await this.NoticeAsync(id, "BLOCKED");
            }
        }
        else if (!this.state.InShip && id is ("scm" or "nav"))
        {
            // Without a ship the two tabs only browse the pages.
            var page = id == "scm" ? Page.Scm : Page.Nav;
            if (page != this.Page)
            {
                this.Page = page;
                pageChanged();
            }
        }
    }

    private DeckButton? Find(string id) => Pages.For(this.Page).FirstOrDefault(b => b.Id == id);

    private async Task NoticeAsync(string id, string text)
    {
        this.notices[id] = text;
        buttonChanged(id);
        await Task.Delay(NoticeTime);
        this.notices.TryRemove(id, out _);
        buttonChanged(id);
    }
}
