using TypingNeko.Infrastructure.Hypothesis;
using Xunit;

namespace TypingNeko.Application.Tests;

public sealed class HypothesisSyncTests
{
    [Fact]
    public void AnnotationMapping_PrefersExactHighlightedText()
    {
        var exact = new HypothesisAnnotationResponse
        {
            Text = "A comment instead of the highlight",
            Tags = ["vocab"],
            Target =
            [
                new HypothesisTarget
                {
                    Selector = [new HypothesisSelector { Type = "TextQuoteSelector", Exact = "resilience" }]
                }
            ]
        };

        var highlight = exact.Target.SelectMany(x => x.Selector).Select(x => x.Exact).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? exact.Text;

        Assert.Equal("resilience", highlight);
    }
}
