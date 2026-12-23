using System.Diagnostics;
using System.Xml.Linq;

namespace ScTelemetryDeck;

/// <summary>Finds the telemetry passphrase that the game saved in its own profile. It is never logged or copied.</summary>
public static class GamePassphrase
{
    private const string Install = @"C:\Program Files\Roberts Space Industries\StarCitizen";

    public static string? Find() => FindIn(Roots());

    public static string? FindIn(IEnumerable<string> roots) =>
        roots.SelectMany(ProfileFiles).OrderByDescending(File.GetLastWriteTimeUtc).Select(Read).FirstOrDefault(p => p is not null);

    private static string[] Roots()
    {
        foreach (var process in Process.GetProcessesByName("StarCitizen"))
        {
            using (process)
            {
                string? exe = null;
                try
                {
                    exe = process.MainModule?.FileName;
                }
                catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
                {
                    // The game's anti-cheat may hide the path; the default folders below still apply.
                }

                if (Path.GetDirectoryName(Path.GetDirectoryName(exe)) is { } root)
                {
                    return [root];
                }
            }
        }

        return new[] { "LIVE", "PTU", "EPTU" }.Select(channel => Path.Combine(Install, channel)).ToArray();
    }

    private static IEnumerable<string> ProfileFiles(string root)
    {
        var clients = Path.Combine(root, "user", "client");
        return Directory.Exists(clients)
            ? Directory.GetDirectories(clients).Select(c => Path.Combine(c, "Profiles", "default", "attributes.xml")).Where(File.Exists)
            : [];
    }

    private static string? Read(string file)
    {
        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var value = XDocument.Load(stream).Descendants("Attr")
                .FirstOrDefault(a => (string?)a.Attribute("name") == "GameTelemetryPassphrase")?.Attribute("value")?.Value.Trim();
            return string.IsNullOrEmpty(value) ? null : value;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            return null;
        }
    }
}
