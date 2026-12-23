using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace ScTelemetryDeck;

/// <summary>Draws a button as SVG, in the same style as icons/pages.py.</summary>
public static partial class ButtonArt
{
    private static readonly ConcurrentDictionary<string, string> Glyphs = new();

    public static string Svg(Look look)
    {
        var color = look.Dim ? Pages.Grey : look.Color;
        var (back, ink, mark) = look.Lit
            ? (color, "#0B0F14", "#0B0F14")
            : ("#0B0F14", look.Dim ? "#7A848E" : "#E8EDF2", color);
        var labelY = look.Note.Length == 0 ? 77 : 68;
        var note = look.Note.Length == 0 ? "" : Text(82, 11, look.Lit ? ink : color, look.Note);
        return $"""
            <svg xmlns="http://www.w3.org/2000/svg" width="90" height="90" viewBox="0 0 90 90">
            <rect width="90" height="90" fill="{back}"/><rect y="87" width="90" height="3" fill="{color}"/>
            <g transform="translate(22 6) scale(0.0898)" fill="{mark}">{Glyphs.GetOrAdd(look.Icon, Load)}</g>
            {Text(labelY, look.Label.Length < 8 ? 14 : 13, ink, look.Label)}{note}</svg>
            """;
    }

    private static string Text(int y, int size, string fill, string text) =>
        $"""<text x="45" y="{y}" fill="{fill}" font-family="Bahnschrift" font-weight="600" font-size="{size}" text-anchor="middle">{text}</text>""";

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
