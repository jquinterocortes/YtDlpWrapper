using System.Globalization;
using System.Text.RegularExpressions;

namespace YtDlpWrapper.Services;

public static partial class YtDlpProgressParser
{
    [GeneratedRegex(@"\[download\]\s+(?<percent>\d+(?:\.\d+)?)%", RegexOptions.CultureInvariant)]
    private static partial Regex PercentRegex();

    /// <summary>Parses the percentage out of a yt-dlp progress line, or returns null
    /// for any other line (destinations, metadata, etc.).</summary>
    public static double? TryParsePercent(string line)
    {
        var match = PercentRegex().Match(line);
        return match.Success
            ? double.Parse(match.Groups["percent"].Value, CultureInfo.InvariantCulture)
            : null;
    }
}
