namespace Clinic.Sync.Common.Helpers;

public static class ColorHelper
{
    public static string? ToHex(int? color)
    {
        if (color is null)
            return null;

        uint argb = unchecked((uint)color.Value);
        byte a = (byte)(argb >> 24);
        byte r = (byte)(argb >> 16);
        byte g = (byte)(argb >> 8);
        byte b = (byte)argb;

        if (a == 0 && color.Value is > 0 and <= 0xFFFFFF)
        {
            r = (byte)(color.Value >> 16);
            g = (byte)(color.Value >> 8);
            b = (byte)color.Value;
        }

        if (a is 0 or 255)
            return $"#{r:X2}{g:X2}{b:X2}";

        return $"#{a:X2}{r:X2}{g:X2}{b:X2}";
    }

    public static int? FromHex(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return null;

        ReadOnlySpan<char> value = hex.AsSpan().Trim();

        if (value.Length > 0 && value[0] == '#')
            value = value[1..];

        if (value.Length == 3)
        {
            value =
                $"{value[0]}{value[0]}" +
                $"{value[1]}{value[1]}" +
                $"{value[2]}{value[2]}";
        }

        if (value.Length == 6)
        {
            if (!TryParseHexByte(value[..2], out byte r) ||
                !TryParseHexByte(value[2..4], out byte g) ||
                !TryParseHexByte(value[4..6], out byte b))
                return null;

            return (r << 16) | (g << 8) | b;
        }

        if (value.Length == 8)
        {
            if (!TryParseHexByte(value[..2], out byte a) ||
                !TryParseHexByte(value[2..4], out byte r) ||
                !TryParseHexByte(value[4..6], out byte g) ||
                !TryParseHexByte(value[6..8], out byte b))
                return null;

            return unchecked((int)(((uint)a << 24) | ((uint)r << 16) | ((uint)g << 8) | b));
        }

        return null;
    }

    private static bool TryParseHexByte(ReadOnlySpan<char> value, out byte result)
    {
        return byte.TryParse(value, System.Globalization.NumberStyles.HexNumber, null, out result);
    }
}
