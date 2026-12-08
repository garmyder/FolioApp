// Folio.Formats.Mobi/Kf8/Writing/Base32.cs

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>The base-32 numbers of KF8 references (digits 0-9, letters A-V), as in <c>kindle:embed:000A</c> or aid="1F".</summary>
internal static class Base32 {
    private const string Digits = "0123456789ABCDEFGHIJKLMNOPQRSTUV";

    public static string Encode(int value, int minWidth = 0) {
        ArgumentOutOfRangeException.ThrowIfNegative(value);

        var text = new System.Text.StringBuilder();
        for (var rest = value; rest != 0; rest /= 32) text.Insert(0, Digits[rest % 32]);

        return text.Length == 0 ? new string('0', Math.Max(1, minWidth)) : text.ToString().PadLeft(minWidth, '0');
    }
}
