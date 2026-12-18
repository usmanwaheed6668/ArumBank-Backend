using System.Net;
using System.Text.RegularExpressions;

namespace ArumBank.Application.Security;

/// <summary>
/// XSS defence for free-text fields (Description, Nickname, BusinessName...).
/// SQL injection is handled separately by 100% parameterised queries; this strips markup before it is ever stored.
/// </summary>
public static partial class InputSanitizer
{
    [GeneratedRegex(@"<(script|style|iframe|object|embed)\b[^>]*>.*?</\1\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex DangerousBlocks();

    [GeneratedRegex(@"<[^>]*>", RegexOptions.Singleline)]
    private static partial Regex AnyTag();

    [GeneratedRegex(@"(?i)(javascript|vbscript|data)\s*:")]
    private static partial Regex ScriptScheme();

    [GeneratedRegex(@"(?i)\bon\w+\s*=")]
    private static partial Regex EventHandler();

    [GeneratedRegex(@"\p{C}", RegexOptions.None)]
    private static partial Regex ControlChars();

    public static string? Clean(string? input, int maxLength = 500)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;

        var s = WebUtility.HtmlDecode(input);          // defeat &lt;script&gt; style double-encoding
        s = DangerousBlocks().Replace(s, string.Empty);
        s = AnyTag().Replace(s, string.Empty);
        s = ScriptScheme().Replace(s, string.Empty);
        s = EventHandler().Replace(s, string.Empty);
        s = ControlChars().Replace(s, " ");
        s = Regex.Replace(s, @"\s{2,}", " ").Trim();

        if (s.Length > maxLength) s = s[..maxLength];
        return s.Length == 0 ? null : s;
    }

    /// <summary>Returns true when the text contained anything that sanitising would change (for validators).</summary>
    public static bool IsClean(string? input) =>
        string.IsNullOrEmpty(input) || string.Equals(Clean(input, int.MaxValue), input.Trim(), StringComparison.Ordinal);
}
