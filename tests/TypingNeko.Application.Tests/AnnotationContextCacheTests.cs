using TypingNeko.Application.Services;
using TypingNeko.Domain.Entities;

namespace TypingNeko.Application.Tests;

public sealed class AnnotationContextCacheTests
{
    [Fact]
    public void AvailableContextRemainsFreshBeyondSevenDays()
    {
        var now = DateTimeOffset.UtcNow;
        var annotation = new HypothesisAnnotation
        {
            ContextStatus = HypothesisContextStatus.Available,
            ContextFetchedAtUtc = now.AddYears(-1)
        };

        Assert.True(AnnotationContextCachePolicy.IsFresh(annotation, now));
        annotation.ContextFetchedAtUtc = null;
        Assert.False(AnnotationContextCachePolicy.IsFresh(annotation, now));
    }

    [Fact]
    public void UnavailableContextIsFreshForFifteenMinutesOnly()
    {
        var now = DateTimeOffset.UtcNow;
        var annotation = new HypothesisAnnotation
        {
            ContextStatus = HypothesisContextStatus.Unavailable,
            ContextFetchedAtUtc = now.AddMinutes(-14)
        };

        Assert.True(AnnotationContextCachePolicy.IsFresh(annotation, now));
        annotation.ContextFetchedAtUtc = now.AddMinutes(-15);
        Assert.False(AnnotationContextCachePolicy.IsFresh(annotation, now));
    }

    [Fact]
    public void UnavailableContextWithReusableSelectorExcerptRemainsFresh()
    {
        var now = DateTimeOffset.UtcNow;
        var annotation = new HypothesisAnnotation
        {
            HighlightText = "users",
            SelectorPrefix = "Scale from Zero to Millions of ",
            SelectorSuffix = " Introduction Scaling a system",
            ContextStatus = HypothesisContextStatus.Unavailable,
            ContextFetchedAtUtc = now.AddYears(-1)
        };

        Assert.True(AnnotationContextCachePolicy.HasReusableSelectorExcerpt(annotation));
        Assert.True(AnnotationContextCachePolicy.IsFresh(annotation, now));
    }

    [Fact]
    public void CacheIsInvalidatedWhenSourceOrQuoteSelectorsChange()
    {
        var annotation = new HypothesisAnnotation
        {
            Uri = "https://example.test/article",
            HighlightText = "word",
            SelectorPrefix = "a ",
            SelectorSuffix = " here",
            ContextStatus = HypothesisContextStatus.Available,
            ContextSentence = "A word here.",
            ContextMatchStart = 2,
            ContextMatchLength = 4,
            ContextFetchedAtUtc = DateTimeOffset.UtcNow
        };

        Assert.False(AnnotationContextCachePolicy.SourceChanged(annotation, annotation.Uri, annotation.HighlightText,
            annotation.SelectorPrefix, annotation.SelectorSuffix));
        Assert.True(AnnotationContextCachePolicy.SourceChanged(annotation, annotation.Uri, annotation.HighlightText,
            "different ", annotation.SelectorSuffix));

        AnnotationContextCachePolicy.Invalidate(annotation);

        Assert.Null(annotation.ContextStatus);
        Assert.Null(annotation.ContextSentence);
        Assert.Null(annotation.ContextMatchStart);
        Assert.Null(annotation.ContextMatchLength);
        Assert.Null(annotation.ContextFetchedAtUtc);
    }
}
