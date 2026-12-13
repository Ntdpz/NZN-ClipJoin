using System.Globalization;
using System.Text.RegularExpressions;

namespace NZN.ClipJoin.Core;

public readonly partial record struct GoProFileName(string Prefix, int ChapterNumber, string RecordingId)
{
    public static bool TryParse(string? fileName, out GoProFileName parsed)
    {
        parsed = default;
        if (fileName is null)
        {
            return false;
        }

        Match match = FileNamePattern().Match(fileName);
        if (!match.Success)
        {
            return false;
        }

        parsed = new GoProFileName(
            match.Groups[1].Value.ToUpperInvariant(),
            int.Parse(match.Groups[2].ValueSpan, CultureInfo.InvariantCulture),
            match.Groups[3].Value);
        return true;
    }

    [GeneratedRegex(@"\A(GH|GX)([0-9]{2})([0-9]{4})\.MP4\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FileNamePattern();
}
