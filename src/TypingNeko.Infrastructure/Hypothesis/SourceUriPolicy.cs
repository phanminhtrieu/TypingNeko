using System.Net;
using System.Net.Sockets;

namespace TypingNeko.Infrastructure.Hypothesis;

public static class SourceUriPolicy
{
    public static IPAddress[] ValidateResolvedAddresses(IEnumerable<IPAddress> addresses)
    {
        var resolved = addresses.ToArray();
        if (resolved.Length == 0 || resolved.Any(address => !IsPublicAddress(address)))
            throw new HttpRequestException("Source host resolved to a non-public network address.");
        return resolved;
    }

    public static bool TryValidate(string? value, out Uri? uri)
    {
        uri = null;
        if (string.IsNullOrWhiteSpace(value) ||
            !Uri.TryCreate(value, UriKind.Absolute, out var candidate) ||
            !TryValidate(candidate))
        {
            return false;
        }

        uri = candidate;
        return true;
    }

    public static bool TryValidate(Uri? uri)
    {
        if (uri is null || !uri.IsAbsoluteUri ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            string.IsNullOrWhiteSpace(uri.DnsSafeHost))
        {
            return false;
        }

        return uri.Scheme == Uri.UriSchemeHttp
            ? uri.Port == 80
            : uri.Port == 443;
    }

    public static bool IsPublicAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            var bytes = address.GetAddressBytes();
            if (address.ScopeId != 0 || IsAllZero(bytes) || IsIpv6Loopback(bytes)) return false;

            // Permit global unicast only. This excludes unspecified, link-local,
            // unique-local, multicast, IPv4-compatible, and transition ranges.
            if ((bytes[0] & 0xE0) != 0x20) return false;
            if (InIpv6Prefix(bytes, [0x20, 0x01, 0x0D, 0xB8], 32)) return false; // documentation
            if (InIpv6Prefix(bytes, [0x20, 0x01, 0x00, 0x00], 23)) return false; // special-purpose assignments
            if (InIpv6Prefix(bytes, [0x20, 0x02], 16)) return false; // 6to4 transition
            if (InIpv6Prefix(bytes, [0x20, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00], 64)) return false;
            return true;
        }

        if (address.AddressFamily != AddressFamily.InterNetwork) return false;
        var v4 = address.GetAddressBytes();
        var first = v4[0];
        var second = v4[1];

        if (first == 0 || first == 10 || first == 127 || first >= 224) return false;
        if (first == 100 && second is >= 64 and <= 127) return false; // shared address space
        if (first == 169 && second == 254) return false;
        if (first == 172 && second is >= 16 and <= 31) return false;
        if (first == 192 && second == 168) return false;
        if (first == 192 && second == 0 && v4[2] == 0) return false;
        if (first == 192 && second == 0 && v4[2] == 2) return false;
        if (first == 192 && second == 88 && v4[2] == 99) return false;
        if (first == 198 && second is 18 or 19) return false;
        if (first == 198 && second == 51 && v4[2] == 100) return false;
        if (first == 203 && second == 0 && v4[2] == 113) return false;
        if (first == 255 && second == 255 && v4[2] == 255 && v4[3] == 255) return false;
        return true;
    }

    private static bool IsAllZero(byte[] bytes) => bytes.All(x => x == 0);

    private static bool IsIpv6Loopback(byte[] bytes) =>
        bytes.Take(15).All(x => x == 0) && bytes[15] == 1;

    private static bool InIpv6Prefix(byte[] address, byte[] prefix, int bitCount)
    {
        var fullBytes = bitCount / 8;
        var remainingBits = bitCount % 8;
        for (var i = 0; i < fullBytes; i++)
        {
            if (address[i] != prefix[i]) return false;
        }

        if (remainingBits == 0) return true;
        var mask = (byte)(0xFF << (8 - remainingBits));
        return (address[fullBytes] & mask) == (prefix[fullBytes] & mask);
    }
}
