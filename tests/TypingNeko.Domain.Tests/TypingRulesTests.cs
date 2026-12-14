using TypingNeko.Domain.Services;
using Xunit;

namespace TypingNeko.Domain.Tests;

public sealed class TypingRulesTests
{
    [Fact]
    public void Normalize_Trims_CaseFoldAndCollapsesWhitespace()
    {
        Assert.Equal("resilience", TypingRules.Normalize("  ReSilience  "));
    }

    [Fact]
    public void Compare_ReportsIncorrectPositionsAndAccuracy()
    {
        var result = TypingRules.Compare("word", "wrod");

        Assert.False(result.IsExact);
        Assert.Equal(2, result.ErrorCount);
        Assert.Contains(1, result.ErrorPositions);
        Assert.Contains(2, result.ErrorPositions);
    }

    [Fact]
    public void Compare_AffirmsExactResponse()
    {
        var result = TypingRules.Compare("vocabulary", "vocabulary");

        Assert.True(result.IsExact);
        Assert.Equal(100m, result.AccuracyPercent);
        Assert.Equal(0, result.ErrorCount);
    }
}
