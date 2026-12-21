using TypingNeko.App.Authentication;

namespace TypingNeko.App.Tests;

public sealed class RoomVocabularyCountSnapshotTests
{
    [Fact]
    public void EncodeAndDecode_PreservesPerRoomCounts()
    {
        var snapshot = new RoomVocabularyCountSnapshot(1, new Dictionary<string, int>
        {
            ["room-a"] = 12,
            ["room-b"] = 0
        });

        var claim = snapshot.Encode(3500);

        Assert.True(RoomVocabularyCountSnapshot.TryDecode(claim, 1, out var decoded));
        Assert.NotNull(decoded);
        Assert.Equal(12, decoded!.Counts["room-a"]);
        Assert.Equal(0, decoded.Counts["room-b"]);
    }

    [Fact]
    public void Decode_RejectsMalformedUnsupportedAndNegativeValues()
    {
        Assert.False(RoomVocabularyCountSnapshot.TryDecode("not-base64", 1, out _));

        var unsupported = new RoomVocabularyCountSnapshot(2, new Dictionary<string, int>()).Encode(3500);
        Assert.False(RoomVocabularyCountSnapshot.TryDecode(unsupported, 1, out _));

        var negative = new RoomVocabularyCountSnapshot(1, new Dictionary<string, int> { ["room-a"] = -1 }).Encode(3500);
        Assert.False(RoomVocabularyCountSnapshot.TryDecode(negative, 1, out _));
    }

    [Fact]
    public void Encode_OmitsOversizedSnapshot()
    {
        var counts = Enumerable.Range(1, 500).ToDictionary(i => $"room-{i}", i => i);
        var snapshot = new RoomVocabularyCountSnapshot(1, counts);

        Assert.Throws<InvalidOperationException>(() => snapshot.Encode(100));
    }
}
