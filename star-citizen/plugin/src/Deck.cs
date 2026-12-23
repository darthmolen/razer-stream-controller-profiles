using System.Collections.Concurrent;
using Sc.Game.Telemetry.V1;

namespace ScTelemetryDeck;

/// <summary>The open page, what each button and dial shows, and what a press or turn does. Knows nothing about the device.</summary>
public sealed class Deck(Func<string, Task<TriggerGameActionStatus>> trigger, IGameKeys keys, Action redraw)
{
    public const int Home = 1, Main = 2, LastPage = 7;
    private const int MaxTurn = 5;
    private static readonly TimeSpan NoticeTime = TimeSpan.FromSeconds(1.5), LongestHold = TimeSpan.FromSeconds(15);
    private readonly ConcurrentDictionary<string, string> notices = new();
    private readonly Dictionary<string, Held> held = [];
    private readonly Dictionary<Dial, int> turns = [];
    private readonly Lock gate = new();
    private volatile ShipState state = ShipState.Offline;
    private Page mode = Page.Scm;
    private Page? wanted;
    private bool systems;

    private sealed class Held(DeckButton button)
    {
        public DeckButton Button { get; } = button;
        public CancellationTokenSource Released { get; } = new();
        public GameKey? Key { get; set; }
        public bool Fired { get; set; }
    }

    /// <summary>How long a button is held before it counts as a hold.</summary>
    public TimeSpan HoldTime { get; init; } = TimeSpan.FromMilliseconds(500);

    /// <summary>The lit round button: 1 is home, 2 the mode's main page, 3 to 7 its extra pages.</summary>
    public int Number { get; private set; } = Home;

    public Page Page => this.systems ? Page.Systems : this.Number == Home ? Page.Home : this.mode;

    private IReadOnlyList<DeckButton?> Buttons => Pages.For(this.Page, this.systems ? Main : this.Number);

    /// <summary>The button at a position on the open page, counted from 1 at the top left; null when it is empty.</summary>
    public DeckButton? ButtonAt(int position) => this.Buttons.ElementAtOrDefault(position - 1);

    public Look LookOf(DeckButton button)
    {
        var look = Pages.Draw(button, this.state);
        look = button.Id == "systems" ? look with { Lit = this.systems } : look;
        return this.notices.TryGetValue(button.Id, out var notice) ? look with { Note = notice } : look;
    }

    public void Update(ShipState next)
    {
        lock (this.gate)
        {
            if (next == this.state)
            {
                return;
            }

            this.state = next;

            // Only a change made in the game turns the page, so a page opened by hand stays open.
            if (Pages.Wanted(next) is { } page && page != this.wanted)
            {
                this.wanted = page;
                (this.mode, this.Number, this.systems) = (page, Main, false);
            }
        }

        redraw();
    }

    public void OpenNumber(int number)
    {
        if (number is >= Home and <= LastPage)
        {
            lock (this.gate)
            {
                (this.Number, this.systems) = (number, false);
            }

            redraw();
        }
    }

    /// <summary>A finger went down on a control. The button is remembered, so a page change can't swap it before release.</summary>
    public void Down(string control, DeckButton? button)
    {
        if (button is null)
        {
            return;
        }

        var press = new Held(button);
        lock (this.gate)
        {
            if (!this.held.TryAdd(control, press))
            {
                return;
            }
        }

        if (button.Opens is { } opens)
        {
            this.Open(opens(this.state));
        }
        else if (Pages.Draw(button, this.state).Dim)
        {
            return;
        }
        else if (button.Key is { } key)
        {
            this.PressKey(press, key);
            _ = this.AfterAsync(press, LongestHold, () => this.Up(control));
        }
        else if (button.HoldKey is not null || button.HoldToSend)
        {
            _ = this.AfterAsync(press, this.HoldTime, () => this.LongPress(control, press));
        }
        else
        {
            _ = this.SendAsync(button);
        }
    }

    public void Up(string control)
    {
        Held? press;
        lock (this.gate)
        {
            if (!this.held.Remove(control, out press))
            {
                return;
            }

            press.Released.Cancel();
            if (press.Key is { } key)
            {
                keys.Up(key);
            }
        }

        var shortPress = !press.Fired && !press.Button.HoldToSend && press.Button.HoldKey is not null;
        if (shortPress && !Pages.Draw(press.Button, this.state).Dim)
        {
            _ = this.SendAsync(press.Button);
        }
    }

    public void ReleaseAll()
    {
        string[] controls;
        lock (this.gate)
        {
            controls = [.. this.held.Where(h => h.Value.Key is not null).Select(h => h.Key)];
        }

        Array.ForEach(controls, this.Up);
    }

    /// <summary>A dial turned. It only counts in the dial's own seat mode, and quick spins are capped.</summary>
    public void Turn(Dial dial, int clicks)
    {
        if (clicks == 0 || this.state.Link != Link.Connected || dial.TurnSeat == default || this.state.Seat != dial.TurnSeat)
        {
            return;
        }

        if (dial.Wheel)
        {
            if (!keys.Wheel(Math.Clamp(clicks, -MaxTurn, MaxTurn)))
            {
                _ = this.NoticeAsync(dial.Click.Id, "BLOCKED");
            }

            return;
        }

        lock (this.gate)
        {
            var running = this.turns.TryGetValue(dial, out var waiting);
            this.turns[dial] = Math.Clamp(waiting + clicks, -MaxTurn, MaxTurn);
            if (!running)
            {
                _ = Task.Run(() => this.TurnAsync(dial));
            }
        }
    }

    private async Task TurnAsync(Dial dial)
    {
        while (true)
        {
            string? action;
            lock (this.gate)
            {
                var waiting = this.turns[dial];
                if (waiting == 0)
                {
                    this.turns.Remove(dial);
                    return;
                }

                this.turns[dial] = waiting - Math.Sign(waiting);
                action = waiting > 0 ? dial.Up : dial.Down;
            }

            if (action is not null && await trigger(action) != TriggerGameActionStatus.Ok)
            {
                _ = this.NoticeAsync(dial.Click.Id, "BLOCKED");
            }
        }
    }

    private void Open(Page page)
    {
        lock (this.gate)
        {
            if (page == Page.Systems)
            {
                this.systems = !this.systems;
            }
            else
            {
                (this.mode, this.Number, this.systems) = (page, Main, false);
            }
        }

        redraw();
    }

    private void LongPress(string control, Held press)
    {
        press.Fired = true;
        if (Pages.Draw(press.Button, this.state).Dim)
        {
            return;
        }

        if (press.Button.HoldToSend)
        {
            _ = this.SendAsync(press.Button);
        }
        else if (press.Button.HoldKey is { } key && this.state.Seat == press.Button.HoldSeat)
        {
            this.PressKey(press, key);
            _ = this.AfterAsync(press, LongestHold, () => this.Up(control));
        }
    }

    private void PressKey(Held press, GameKey key)
    {
        bool sent;
        lock (this.gate)
        {
            if (press.Released.IsCancellationRequested)
            {
                return;
            }

            sent = keys.Down(key);
            press.Key = sent ? key : null;
        }

        if (!sent)
        {
            _ = this.NoticeAsync(press.Button.Id, "BLOCKED");
        }
    }

    private async Task AfterAsync(Held press, TimeSpan time, Action action)
    {
        await Task.Delay(time, press.Released.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!press.Released.IsCancellationRequested)
        {
            action();
        }
    }

    private async Task SendAsync(DeckButton button)
    {
        if (button.Action?.Invoke(this.state) is { } action && await trigger(action) != TriggerGameActionStatus.Ok)
        {
            await this.NoticeAsync(button.Id, "BLOCKED");
        }
    }

    private async Task NoticeAsync(string id, string text)
    {
        this.notices[id] = text;
        redraw();
        await Task.Delay(NoticeTime);
        this.notices.TryRemove(id, out _);
        redraw();
    }
}
