using System.Net;
using System.Text.RegularExpressions;

namespace Impact.Infrastructure.Mapping;

/// <summary>
/// Converts the small HTML fragment WolneLektury returns into a plain-text
/// description: strips tags, decodes entities, and collapses whitespace.
/// </summary>
public static partial class HtmlText
{
    private const int MaxDescriptionLength = 500;

    public static string? ToPlainText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var withoutTags = TagRegex().Replace(html, " ");
        var decoded = WebUtility.HtmlDecode(withoutTags);
        var collapsed = WhitespaceRegex().Replace(decoded, " ").Trim();

        if (collapsed.Length == 0)
        {
            return null;
        }

        return collapsed.Length <= MaxDescriptionLength
            ? collapsed
            : collapsed[..MaxDescriptionLength].TrimEnd() + "…"; // ellipsis
    }

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
