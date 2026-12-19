using TypingNeko.Infrastructure.Hypothesis;

namespace TypingNeko.Application.Tests;

public sealed class SourceSentenceExtractorTests
{
    private static readonly (string Html, string Exact, string? Prefix, string? Suffix, string Sentence)[] Fixtures =
    [
        ("<p>Learning vocabulary improves memory.</p>", "vocabulary", "Learning ", " improves", "Learning vocabulary improves memory."),
        ("<p>Learning <em>vocabulary</em> improves memory.</p>", "vocabulary", "Learning ", " improves", "Learning vocabulary improves memory."),
        ("<p>Fish &amp; chips taste good.</p>", "chips", "Fish & ", " taste", "Fish & chips taste good."),
        ("<p>A word <span>in</span> <b>context</b> matters.</p>", "in context", "A word ", " matters", "A word in context matters."),
        ("<p>Apple grows. Apple falls.</p>", "Apple", "Apple grows. ", " falls.", "Apple falls."),
        ("<h2>Practice daily!</h2><p>Another note.</p>", "Practice", null, " daily!", "Practice daily!"),
        ("<p>She said, &quot;hello&quot; today.</p>", "hello", "She said, \"", "\" today", "She said, \"hello\" today."),
        ("<p>First line\n second line ends.</p>", "second line", "First line ", " ends", "First line second line ends."),
        ("<p>Use <code>async</code> methods safely.</p>", "async", "Use ", " methods", "Use async methods safely."),
        ("<p>We study café culture.</p>", "café", "We study ", " culture", "We study café culture."),
        ("<p>Typing saves time.</p>", "typing", "", " saves", "Typing saves time."),
        ("<p>Numbers like 3.14 are common.</p>", "3.14", "Numbers like ", " are", "Numbers like 3.14 are common."),
        ("<p>Wait... then continue.</p>", "then", "Wait... ", " continue", "then continue."),
        ("<div>Block one.</div><div>Block two matters.</div>", "Block two", null, " matters", "Block two matters."),
        ("<p>Read (carefully) before acting.</p>", "carefully", "Read (", ") before", "Read (carefully) before acting."),
        ("<p>Unicode — words stay readable.</p>", "words", "Unicode — ", " stay", "Unicode — words stay readable."),
        ("<p>Ask a question? Continue after.</p>", "question", "Ask a ", "?", "Ask a question?"),
        ("<p>Finish this phrase: blue sky!</p>", "blue sky", "Finish this phrase: ", "!", "Finish this phrase: blue sky!"),
        ("<p>At the edge.</p>", "At", null, " the", "At the edge."),
        ("<p>End with punctuation!</p>", "punctuation", "End with ", "!", "End with punctuation!")
    ];

    [Fact]
    public void ExtractsExpectedSentenceAndMatchForAtLeastNineteenOfTwentyFixtures()
    {
        var extractor = new SourceSentenceExtractor();
        var successful = 0;

        foreach (var fixture in Fixtures)
        {
            var result = extractor.Extract(fixture.Html, fixture.Exact, fixture.Prefix, fixture.Suffix);
            var expectedStart = fixture.Sentence.IndexOf(fixture.Exact, StringComparison.OrdinalIgnoreCase);
            if (result.IsAvailable && result.Sentence == fixture.Sentence &&
                result.MatchStart == expectedStart && result.MatchLength == fixture.Exact.Length)
            {
                successful++;
            }
        }

        Assert.True(successful >= 19, $"Expected at least 19/20 correct extractions, got {successful}/20.");
    }

    [Fact]
    public void RejectsAmbiguousQuoteWithoutMatchingAnchors()
    {
        var result = new SourceSentenceExtractor().Extract("<p>Cat runs. Cat sleeps.</p>", "Cat", null, null);
        Assert.False(result.IsAvailable);
    }

    [Fact]
    public void ExcludesScriptStyleAndTemplateContent()
    {
        var result = new SourceSentenceExtractor().Extract(
            "<p>Visible target here.</p><script>target secret</script><style>target{color:red}</style><template>target hidden</template>",
            "target", "Visible ", " here");
        Assert.True(result.IsAvailable);
        Assert.Equal("Visible target here.", result.Sentence);
    }

    [Fact]
    public void MissingQuoteReturnsUnavailable()
    {
        var result = new SourceSentenceExtractor().Extract("<p>A different sentence.</p>", "missing", null, null);
        Assert.False(result.IsAvailable);
    }
}
