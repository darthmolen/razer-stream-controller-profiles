using Grpc.Core;
using Grpc.Net.Client;
using Sc.Game.Telemetry.V1;

namespace ScTelemetryDeck;

/// <summary>Keeps one telemetry stream open to the game on this PC and reconnects when it drops.</summary>
public sealed class TelemetryClient(Func<string?> passphrase, Action<ShipState> changed, Action<string> log, int port = 2942)
    : IAsyncDisposable
{
    private static readonly TimeSpan Retry = TimeSpan.FromSeconds(3), Stale = TimeSpan.FromSeconds(5);
    private readonly CancellationTokenSource stop = new();
    private Task loop = Task.CompletedTask;
    private volatile Connection? current;
    private ShipState last = ShipState.Offline;

    private sealed record Connection(GameTelemetryService.GameTelemetryServiceClient Service, Metadata Headers);

    public void Start() => this.loop = Task.Run(this.RunAsync);

    /// <summary>Sends one action for one press. Returns what the game answered.</summary>
    public async Task<TriggerGameActionStatus> TriggerAsync(string action)
    {
        if (this.current is not { } link)
        {
            return TriggerGameActionStatus.Failed;
        }

        try
        {
            var reply = await link.Service.TriggerGameActionAsync(
                new TriggerGameActionRequest { ActionName = action }, link.Headers, DateTime.UtcNow.AddSeconds(3), this.stop.Token);
            log($"{action}: {reply.Status}");
            return reply.Status;
        }
        catch (RpcException e)
        {
            log($"{action}: {e.StatusCode}");
            return TriggerGameActionStatus.Failed;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await this.stop.CancelAsync();
        await this.loop;
        this.stop.Dispose();
    }

    private async Task RunAsync()
    {
        while (!this.stop.IsCancellationRequested)
        {
            var link = Link.Offline;
            try
            {
                if (passphrase() is { } secret)
                {
                    await this.StreamAsync(secret);
                }
                else
                {
                    link = Link.NoPassphrase;
                }
            }
            catch (RpcException e) when (e.StatusCode == StatusCode.Unauthenticated)
            {
                link = Link.WrongPassphrase;
            }
            catch (Exception e) when (e is RpcException or OperationCanceledException)
            {
                // The game is closed, still starting, or stopped sending: try again below.
            }
            catch (Exception e)
            {
                log($"unexpected: {e.GetType().Name}: {e.Message}");
            }

            this.current = null;
            this.Publish(new ShipState { Link = link });
            await Task.Delay(Retry, this.stop.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private async Task StreamAsync(string secret)
    {
        using var channel = GrpcChannel.ForAddress($"http://127.0.0.1:{port}");
        var link = new Connection(new(channel), new Metadata { { "authorization", $"Bearer {secret}" } });
        using var silence = CancellationTokenSource.CreateLinkedTokenSource(this.stop.Token);
        silence.CancelAfter(Stale);
        using var call = link.Service.TelemetryStream(new TelemetryStreamRequest(), link.Headers, cancellationToken: silence.Token);
        while (await call.ResponseStream.MoveNext(silence.Token))
        {
            silence.CancelAfter(Stale);
            this.current = link;
            this.Publish(ShipState.From(call.ResponseStream.Current));
        }
    }

    private void Publish(ShipState state)
    {
        if (state == this.last)
        {
            return;
        }

        if (state.Link != this.last.Link)
        {
            log($"link: {state.Link}");
        }

        this.last = state;
        changed(state);
    }
}
