using TypingNeko.Domain.Entities;

namespace TypingNeko.Application.Services;

public static class AnnotationContextCachePolicy
{
    public static bool IsFresh(HypothesisAnnotation annotation, DateTimeOffset nowUtc)
    {
        if (annotation.ContextFetchedAtUtc is not { } fetchedAt) return false;
        return annotation.ContextStatus switch
        {
            HypothesisContextStatus.Available => true,
            HypothesisContextStatus.Unavailable => HasReusableSelectorExcerpt(annotation) ||
                fetchedAt > nowUtc - TimeSpan.FromMinutes(15),
            _ => false
        };
    }

    public static bool HasReusableSelectorExcerpt(HypothesisAnnotation annotation)
    {
        var exact = annotation.HighlightText;
        var prefixLength = annotation.SelectorPrefix?.Length ?? 0;
        var suffixLength = annotation.SelectorSuffix?.Length ?? 0;
        return !string.IsNullOrWhiteSpace(exact) &&
            prefixLength + suffixLength >= 12 &&
            prefixLength + exact.Length + suffixLength <= 2000;
    }

    public static bool SourceChanged(
        HypothesisAnnotation annotation,
        string uri,
        string highlightText,
        string? prefix,
        string? suffix) =>
        !string.Equals(annotation.Uri, uri, StringComparison.Ordinal) ||
        !string.Equals(annotation.HighlightText, highlightText, StringComparison.Ordinal) ||
        !string.Equals(annotation.SelectorPrefix, prefix, StringComparison.Ordinal) ||
        !string.Equals(annotation.SelectorSuffix, suffix, StringComparison.Ordinal);

    public static void Invalidate(HypothesisAnnotation annotation)
    {
        annotation.ContextStatus = null;
        annotation.ContextSentence = null;
        annotation.ContextMatchStart = null;
        annotation.ContextMatchLength = null;
        annotation.ContextFetchedAtUtc = null;
    }
}
