using System.Globalization;
using System.Text;

namespace TypingNeko.Domain.Services;

public sealed record CharacterComparison(decimal AccuracyPercent, int ErrorCount, IReadOnlySet<int> ErrorPositions, bool IsExact);

public static class TypingRules
{
    public static string Normalize(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormC).Trim().ToLowerInvariant();
        return string.Join(' ', normalized.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    public static CharacterComparison Compare(string expected, string typed)
    {
        var expectedCharacters = expected.ToCharArray();
        var typedCharacters = typed.ToCharArray();
        var positions = new HashSet<int>();
        var length = Math.Max(expectedCharacters.Length, typedCharacters.Length);

        for (var index = 0; index < length; index++)
        {
            var matches = index < expectedCharacters.Length && index < typedCharacters.Length && expectedCharacters[index] == typedCharacters[index];
            if (!matches) positions.Add(index);
        }

        var accuracy = length == 0 ? 100m : Math.Round((decimal)(length - positions.Count) / length * 100m, 2);
        return new CharacterComparison(accuracy, positions.Count, positions, positions.Count == 0 && expectedCharacters.Length == typedCharacters.Length);
    }

    public static CharacterComparison CompareCaseInsensitive(string expected, string typed)
        => Compare(expected.ToLowerInvariant(), typed.ToLowerInvariant());
}
