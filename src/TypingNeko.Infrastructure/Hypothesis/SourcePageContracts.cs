namespace TypingNeko.Infrastructure.Hypothesis;

public sealed record SourceSentenceResult(string? Sentence, int? MatchStart, int? MatchLength)
{
    public bool IsAvailable => Sentence is not null && MatchStart is not null && MatchLength is > 0;
    public static SourceSentenceResult Unavailable { get; } = new(null, null, null);
}

public sealed record SourceQuoteRequest(string AnnotationId, Uri SourceUri, string Exact, string? Prefix, string? Suffix);

public interface ISourcePageProvider
{
    Task<SourceSentenceResult> ResolveSentenceAsync(
        Uri sourceUri,
        string exact,
        string? prefix,
        string? suffix,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, SourceSentenceResult>> ResolveSentencesAsync(
        IReadOnlyCollection<SourceQuoteRequest> requests,
        CancellationToken cancellationToken = default);
}
