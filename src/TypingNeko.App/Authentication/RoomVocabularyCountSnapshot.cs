using System.Text;
using System.Text.Json;

namespace TypingNeko.App.Authentication;

public sealed class RoomVocabularyCountSnapshot
{
    public const string ClaimType = "urn:typingneko:room-active-vocabulary-counts";

    private readonly int version;
    private readonly IReadOnlyDictionary<string, int> counts;

    public RoomVocabularyCountSnapshot(int version, IReadOnlyDictionary<string, int> counts)
    {
        this.version = version;
        this.counts = new Dictionary<string, int>(counts, StringComparer.Ordinal);
    }

    public IReadOnlyDictionary<string, int> Counts => counts;

    public string Encode(int maximumProtectedCookieBytes)
    {
        var payload = JsonSerializer.Serialize(new Payload(version, counts));
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(payload));
        return Encoding.UTF8.GetByteCount(encoded) <= maximumProtectedCookieBytes
            ? encoded
            : throw new InvalidOperationException("The room-count snapshot exceeds the protected-cookie byte budget.");
    }

    public static bool TryDecode(string? claimValue, int expectedVersion, out RoomVocabularyCountSnapshot? snapshot)
    {
        snapshot = null;
        if (string.IsNullOrWhiteSpace(claimValue)) return false;

        try
        {
            var json = Encoding.UTF8.GetString(Convert.FromBase64String(claimValue));
            var payload = JsonSerializer.Deserialize<Payload>(json);
            if (payload is null || payload.Version != expectedVersion || payload.Counts is null) return false;

            var validated = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var (groupId, count) in payload.Counts)
            {
                if (string.IsNullOrWhiteSpace(groupId) || count < 0) return false;
                validated[groupId] = count;
            }

            snapshot = new RoomVocabularyCountSnapshot(payload.Version, validated);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (NotSupportedException)
        {
            return false;
        }
    }

    private sealed record Payload(int Version, IReadOnlyDictionary<string, int>? Counts);
}
