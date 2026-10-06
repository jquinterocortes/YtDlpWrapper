using System.Text.RegularExpressions;

namespace YtDlpWrapper.Services;

public static partial class CommandLineTokenizer
{
    // Splits a command line into tokens, honoring double quotes so presets can be
    // entered as readable text (e.g. -f "bv*+ba/b") and stored as argument tokens.
    [GeneratedRegex("""(?<token>[^"\s]+)|(?<quoted>"[^"]*")""")]
    private static partial Regex TokenRegex();

    public static IReadOnlyList<string> Split(string commandLine)
    {
        List<string> tokens = [];
        foreach (Match match in TokenRegex().Matches(commandLine))
        {
            var value = match.Groups["quoted"].Success
                ? match.Groups["quoted"].Value.Trim('"')
                : match.Groups["token"].Value;
            if (value.Length > 0)
            {
                tokens.Add(value);
            }
        }

        return tokens;
    }
}
