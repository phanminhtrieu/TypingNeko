namespace TypingNeko.App.Authentication;

public sealed class RoomCountCookieOptions
{
    public const string SectionName = "RoomCountCookie";

    public int Version { get; set; } = 1;
    public int MaximumProtectedCookieBytes { get; set; } = 3500;
}
