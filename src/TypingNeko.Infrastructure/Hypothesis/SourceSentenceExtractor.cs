using System.Text;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace TypingNeko.Infrastructure.Hypothesis;

public sealed class SourceSentenceExtractor
{
    private const int MaximumVisibleTextLength = 256_000;
    private const int MaximumSentenceLength = 2_000;
    private static readonly HashSet<string> ExcludedElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "SCRIPT", "STYLE", "TEMPLATE", "NOSCRIPT", "SVG", "CANVAS", "IFRAME", "OBJECT", "EMBED"
    };
    private static readonly HashSet<string> BlockElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "ADDRESS", "ARTICLE", "ASIDE", "BLOCKQUOTE", "BR", "DD", "DIV", "DL", "DT", "FIELDSET",
        "FIGCAPTION", "FIGURE", "FOOTER", "FORM", "H1", "H2", "H3", "H4", "H5", "H6", "HEADER",
        "HR", "LI", "MAIN", "NAV", "OL", "P", "PRE", "SECTION", "TABLE", "TR", "UL"
    };

    public SourceSentenceResult Extract(string html, string exact, string? prefix, string? suffix)
    {
        if (string.IsNullOrWhiteSpace(html) || string.IsNullOrWhiteSpace(exact) || exact.Length > 500)
            return SourceSentenceResult.Unavailable;

        var parser = new HtmlParser();
        var document = parser.ParseDocument(html);
        if (document.Body is null) return SourceSentenceResult.Unavailable;

        var rawText = new StringBuilder(Math.Min(html.Length, MaximumVisibleTextLength));
        AppendVisibleText(document.Body, rawText);
        if (rawText.Length > MaximumVisibleTextLength) return SourceSentenceResult.Unavailable;

        var visible = NormalizeWhitespace(rawText.ToString()).Normalize(NormalizationForm.FormC);
        var normalizedExact = NormalizeWhitespace(exact).Normalize(NormalizationForm.FormC);
        if (normalizedExact.Length == 0) return SourceSentenceResult.Unavailable;

        var normalizedPrefix = string.IsNullOrEmpty(prefix) ? null : NormalizeWhitespace(prefix).Normalize(NormalizationForm.FormC);
        var normalizedSuffix = string.IsNullOrEmpty(suffix) ? null : NormalizeWhitespace(suffix).Normalize(NormalizationForm.FormC);
        var matches = FindMatches(visible, normalizedExact, StringComparison.Ordinal);
        if (matches.Count == 0)
            matches = FindMatches(visible, normalizedExact, StringComparison.OrdinalIgnoreCase);
        if (matches.Count > 1)
        {
            matches = matches.Where(index => MatchesAnchors(visible, index, normalizedExact.Length, normalizedPrefix, normalizedSuffix)).ToList();
        }
        if (matches.Count != 1) return SourceSentenceResult.Unavailable;

        var matchStart = matches[0];
        var matchEnd = matchStart + normalizedExact.Length;
        var sentenceStart = FindSentenceStart(visible, matchStart);
        var sentenceEnd = FindSentenceEnd(visible, matchEnd);
        while (sentenceStart < sentenceEnd && char.IsWhiteSpace(visible[sentenceStart])) sentenceStart++;
        while (sentenceEnd > sentenceStart && char.IsWhiteSpace(visible[sentenceEnd - 1])) sentenceEnd--;
        if (sentenceEnd - sentenceStart > MaximumSentenceLength || matchStart < sentenceStart || matchEnd > sentenceEnd)
            return SourceSentenceResult.Unavailable;

        var sentence = visible[sentenceStart..sentenceEnd];
        return new SourceSentenceResult(sentence, matchStart - sentenceStart, normalizedExact.Length);
    }

    private static void AppendVisibleText(INode node, StringBuilder output)
    {
        if (node is IElement element)
        {
            if (ExcludedElements.Contains(element.TagName) || element.HasAttribute("hidden") ||
                string.Equals(element.GetAttribute("aria-hidden"), "true", StringComparison.OrdinalIgnoreCase))
                return;

            var isBlock = BlockElements.Contains(element.TagName);
            if (isBlock) AppendSeparator(output);
            foreach (var child in node.ChildNodes) AppendVisibleText(child, output);
            if (isBlock) AppendSeparator(output);
            return;
        }

        if (node.NodeType == NodeType.Text)
        {
            output.Append(node.TextContent);
            if (output.Length > MaximumVisibleTextLength) return;
        }
    }

    private static void AppendSeparator(StringBuilder output)
    {
        if (output.Length > 0 && !char.IsWhiteSpace(output[^1])) output.Append(' ');
    }

    private static string NormalizeWhitespace(string value)
    {
        var result = new StringBuilder(value.Length);
        var pendingSpace = false;
        foreach (var character in value)
        {
            if (char.IsWhiteSpace(character))
            {
                pendingSpace = result.Length > 0;
                continue;
            }

            if (pendingSpace) result.Append(' ');
            result.Append(character);
            pendingSpace = false;
        }

        return result.ToString();
    }

    private static List<int> FindMatches(string text, string exact, StringComparison comparison)
    {
        var matches = new List<int>();
        var offset = 0;
        while (offset <= text.Length - exact.Length)
        {
            var found = text.IndexOf(exact, offset, comparison);
            if (found < 0) break;
            matches.Add(found);
            offset = found + Math.Max(1, exact.Length);
        }
        return matches;
    }

    private static bool MatchesAnchors(string text, int start, int exactLength, string? prefix, string? suffix)
    {
        if (!string.IsNullOrEmpty(prefix))
        {
            var prefixStart = Math.Max(0, start - prefix.Length);
            var availablePrefix = text[prefixStart..start];
            if (!availablePrefix.EndsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
        }

        if (!string.IsNullOrEmpty(suffix))
        {
            var suffixStart = start + exactLength;
            var suffixEnd = Math.Min(text.Length, suffixStart + suffix.Length);
            var availableSuffix = text[suffixStart..suffixEnd];
            if (!availableSuffix.StartsWith(suffix, StringComparison.OrdinalIgnoreCase)) return false;
        }

        return true;
    }

    private static int FindSentenceStart(string text, int matchStart)
    {
        var boundary = text.LastIndexOfAny(['.', '!', '?'], Math.Max(0, matchStart - 1));
        var start = boundary + 1;
        while (start < matchStart && char.IsWhiteSpace(text[start])) start++;
        return start;
    }

    private static int FindSentenceEnd(string text, int matchEnd)
    {
        var boundary = text.IndexOfAny(['.', '!', '?'], matchEnd);
        if (boundary < 0) return text.Length;

        var end = boundary + 1;
        while (end < text.Length && text[end] is '"' or '\'' or '”' or '’' or ')' or ']' or '}') end++;
        return end;
    }
}
