using FakeGame;
using Sc.Game.Telemetry.V1;

// Stands in for Star Citizen on the real port, and changes master mode every ten seconds. Close the game first.
var game = new Game();
await using var app = Game.Host(game, 2942);
await app.StartAsync();
Console.WriteLine("Fake game on 127.0.0.1:2942. Ctrl+C stops it.");
for (var nav = true; ; nav = !nav)
{
    await Task.Delay(TimeSpan.FromSeconds(10));
    game.SetMode(nav ? VehicleMasterMode.Navigation : VehicleMasterMode.Scm);
    Console.WriteLine($"{(nav ? "NAV" : "SCM")}, actions so far: {string.Join(", ", game.Received)}");
}
