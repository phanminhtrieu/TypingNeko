using TypingNeko.Domain.Entities;

namespace TypingNeko.Application.Services;

public static class AnnotationContextCachePolicy
{
    public static bool IsFresh(HypothesisAnnotation annotation, DateTimeOffset nowUtc)
    {
        if (annotation.ContextFetchedAtUtc is not { } fetchedAt) return false;
        return annotation.ContextStatus switch
        {
            HypothesisContextStatus.Available => fetchedAt > nowUtc - TimeSpan.FromDays(7),
            HypothesisContextStatus.Unavailable => fetchedAt > nowUtc - TimeSpan.FromMinutes(15),
            _ => false
        };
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
