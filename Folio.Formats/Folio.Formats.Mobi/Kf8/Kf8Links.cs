// Folio.Formats.Mobi/Kf8/Kf8Links.cs

namespace Folio.Formats.Mobi.Kf8;

/// <summary>The "kindle:" references that KF8 markup uses instead of file names.</summary>
internal static class Kf8Links {
    public const string Scheme = "kindle:";
    public const string EmbedPrefix = "kindle:embed:";
    public const string PositionPrefix = "kindle:pos:";

    private const string Base32Digits = "0123456789ABCDEFGHIJKLMNOPQRSTUV";

    /// <summary>Parses the base-32 numbers (digits 0-9 and A-V) that KF8 uses for resource and fragment ids.</summary>
    public static int? ParseBase32(ReadOnlySpan<char> text) {
        if (text.IsEmpty) return null;

        long value = 0;
        foreach (var c in text) {
            var digit = Base32Digits.IndexOf(char.ToUpperInvariant(c));
            if (digit < 0) return null;

            value = value * 32 + digit;
            if (value > int.MaxValue) return null;
        }

        return (int)value;
    }

    /// <summary>Returns the 1-based image index of "kindle:embed:0007?mime=image/jpeg", or null for any other reference.</summary>
    public static int? ParseEmbed(string reference) {
        if (!reference.StartsWith(EmbedPrefix, StringComparison.Ordinal)) return null;

        var id = reference.AsSpan(EmbedPrefix.Length);
        var query = id.IndexOf('?');
        return ParseBase32(query >= 0 ? id[..query] : id);
    }

    /// <summary>Parses "kindle:pos:fid:004M:off:0000000067" into the index of a fragment and an offset inside it (both base 32).</summary>
    public static bool TryParsePosition(string reference, out int fragment, out int offset) {
        fragment = offset = 0;
        if (!reference.StartsWith(PositionPrefix, StringComparison.Ordinal)) return false;

        if (reference[PositionPrefix.Length..].Split(':') is not ["fid", var fid, "off", var off]
            || ParseBase32(fid) is not { } parsedFragment
            || ParseBase32(off) is not { } parsedOffset)
            return false;

        fragment = parsedFragment;
        offset = parsedOffset;
        return true;
    }
}
