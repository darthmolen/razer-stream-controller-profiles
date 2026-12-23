using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace ScTelemetryDeck;

/// <summary>Draws a button as SVG, an icon with no text: the Loupedeck software writes the label itself.</summary>
public static partial class ButtonArt
{
    private static readonly ConcurrentDictionary<string, string> Glyphs = new();

    public static string Svg(Look look)
    {
        var color = look.Dim ? Pages.Grey : look.Color;
        var (back, mark) = look.Lit ? (color, "#0B0F14") : ("#0B0F14", color);
        return $"""
            <svg xmlns="http://www.w3.org/2000/svg" width="90" height="90" viewBox="0 0 90 90">
            <rect width="90" height="90" fill="{back}"/><g transform="translate(7 7) scale(0.1484)" fill="{mark}">{Glyphs.GetOrAdd(look.Icon, Load)}</g></svg>
            """;
    }

    private static string Load(string icon)
    {
        using var stream = typeof(ButtonArt).Assembly.GetManifestResourceStream($"icons/{icon}")
            ?? throw new InvalidOperationException($"The icon {icon} is not in the plugin.");
        using var reader = new StreamReader(stream);
        var body = Inner().Match(reader.ReadToEnd()).Groups[1].Value;
        return Fill().Replace(Backdrop().Replace(body, ""), "");
    }

    [GeneratedRegex("<svg[^>]*>(.*)</svg>", RegexOptions.Singleline)]
    private static partial Regex Inner();

    [GeneratedRegex("<path d=\"M0 0h512v512H0z\"[^>]*/>")]
    private static partial Regex Backdrop();

    [GeneratedRegex("fill=\"#[0-9a-fA-F]+\"")]
    private static partial Regex Fill();
}
