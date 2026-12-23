using System.Collections.Concurrent;
using Grpc.Core;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Sc.Game.Telemetry.V1;
using Deploy = Sc.Game.Telemetry.V1.VehicleComponentDeploymentState;

namespace FakeGame;

/// <summary>A stand-in for the game's telemetry service: one ship that obeys the actions the deck sends.</summary>
public sealed class Game : GameTelemetryService.GameTelemetryServiceBase
{
    private readonly Lock gate = new();
    private VehicleMasterMode mode = VehicleMasterMode.Scm;
    private ActorOperatorMode seat = ActorOperatorMode.Combat;
    private Deploy gear = Deploy.Deployed;
    private bool coupled = true;
    private bool onFoot;

    /// <summary>The only passphrase accepted; null accepts any.</summary>
    public string? Passphrase { get; init; }

    public TimeSpan GearTime { get; init; } = TimeSpan.FromSeconds(6);

    public ConcurrentQueue<string> Received { get; } = new();

    /// <summary>Stands up from the pilot seat, or sits down again.</summary>
    public void SetOnFoot(bool value)
    {
        lock (this.gate)
        {
            this.onFoot = value;
        }
    }

    /// <summary>Changes the master mode as a stick button would, without the deck.</summary>
    public void SetMode(VehicleMasterMode next)
    {
        lock (this.gate)
        {
            this.mode = next;
            this.seat = next == VehicleMasterMode.Scm ? ActorOperatorMode.Combat : ActorOperatorMode.QuantumNavigation;
        }
    }

    public static WebApplication Host(Game game, int port)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.ListenLocalhost(port, o => o.Protocols = HttpProtocols.Http2));
        builder.Services.AddGrpc();
        builder.Services.AddSingleton(game);
        var app = builder.Build();
        app.MapGrpcService<Game>();
        return app;
    }

    public override async Task TelemetryStream(
        TelemetryStreamRequest request, IServerStreamWriter<TelemetryStreamResponse> stream, ServerCallContext context)
    {
        this.Check(context);
        while (!context.CancellationToken.IsCancellationRequested)
        {
            await stream.WriteAsync(this.Frame());
            await Task.Delay(50);
        }
    }

    public override Task<TriggerGameActionResponse> TriggerGameAction(TriggerGameActionRequest request, ServerCallContext context)
    {
        this.Check(context);
        this.Received.Enqueue(request.ActionName);
        var status = TriggerGameActionStatus.Ok;
        lock (this.gate)
        {
            switch (request.ActionName)
            {
                case "v_master_mode_set_scm": this.SetMode(VehicleMasterMode.Scm); break;
                case "v_master_mode_set_nav": this.SetMode(VehicleMasterMode.Navigation); break;
                case "v_set_guns_mode": this.seat = ActorOperatorMode.Combat; break;
                case "v_operator_mode_cycle_forward": this.seat = ActorOperatorMode.Missile; break;
                case "v_set_scan_mode": this.seat = ActorOperatorMode.Scanning; break;
                case "v_set_mining_mode": this.seat = ActorOperatorMode.Mining; break;
                case "v_set_salvage_mode": this.seat = ActorOperatorMode.Salvage; break;
                case "v_set_quantum_mode": this.seat = ActorOperatorMode.QuantumNavigation; break;
                case "v_ifcs_vector_decoupling_toggle": this.coupled = !this.coupled; break;
                case "v_toggle_landing_system": _ = this.MoveGearAsync(); break;
                case "v_atc_request": status = TriggerGameActionStatus.Filtered; break;
            }
        }

        return Task.FromResult(new TriggerGameActionResponse { Status = status });
    }

    private async Task MoveGearAsync()
    {
        Deploy goal;
        lock (this.gate)
        {
            (this.gear, goal) = this.gear == Deploy.Deployed ? (Deploy.Retracting, Deploy.Retracted) : (Deploy.Deploying, Deploy.Deployed);
        }

        await Task.Delay(this.GearTime);
        lock (this.gate)
        {
            this.gear = goal;
        }
    }

    private void Check(ServerCallContext context)
    {
        if (this.Passphrase is not null && context.RequestHeaders.GetValue("authorization") != $"Bearer {this.Passphrase}")
        {
            throw new RpcException(new Status(StatusCode.Unauthenticated, "wrong passphrase"));
        }
    }

    private TelemetryStreamResponse Frame()
    {
        lock (this.gate)
        {
            var scm = this.mode == VehicleMasterMode.Scm;
            return new TelemetryStreamResponse
            {
                Actor = new()
                {
                    State = new()
                    {
                        OperatorMode = this.seat,
                        Locomotion = this.onFoot ? ActorLocomotionState.OnFoot : ActorLocomotionState.Seated,
                    },
                },
                Weapons = new() { Settings = new() { GimbalsLocked = true } },
                Vehicle = this.onFoot ? null : new()
                {
                    State = new()
                    {
                        Name = "Fake Ship",
                        MasterMode = new() { Mode = this.mode, Spooled = scm },
                        Power = new() { ShieldGenerators = scm },
                        Shields = new() { Level = scm ? 1 : 0 },
                        Flight = new()
                        {
                            State = new() { Gear = this.gear, Vtol = Deploy.Unspecified, Transformation = Deploy.Retracted },
                            Settings = new()
                            {
                                IfcsCoupled = new() { Enabled = true, Active = this.coupled },
                            },
                        },
                    },
                },
            };
        }
    }
}
