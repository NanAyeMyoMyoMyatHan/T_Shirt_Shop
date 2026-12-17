using System.Globalization;

namespace T_Shirt_Shop_Shared;

public static class ColorNameHelper
{
    private static readonly (string Name, int R, int G, int B)[] NamedPalette =
    {
        ("Black", 17, 17, 17),
        ("Charcoal", 41, 42, 38),
        ("White", 255, 255, 255),
        ("Off White", 247, 245, 239),
        ("Cream", 245, 240, 225),
        ("Sand", 231, 225, 215),
        ("Beige", 214, 198, 175),
        ("Khaki", 195, 176, 145),
        ("Tan", 210, 180, 140),
        ("Camel", 193, 154, 107),
        ("Brown", 111, 78, 55),
        ("Chocolate", 75, 46, 30),
        ("Muted Olive", 135, 144, 120),
        ("Olive", 107, 118, 76),
        ("Sage", 156, 175, 136),
        ("Forest Green", 34, 84, 61),
        ("Emerald", 16, 138, 88),
        ("Mint", 152, 221, 192),
        ("Teal", 20, 130, 135),
        ("Cyan", 0, 180, 216),
        ("Sky Blue", 115, 185, 235),
        ("Light Blue", 165, 205, 238),
        ("Blue", 37, 99, 235),
        ("Royal Blue", 30, 64, 175),
        ("Navy", 24, 38, 78),
        ("Indigo", 67, 56, 202),
        ("Purple", 126, 34, 206),
        ("Lavender", 196, 181, 253),
        ("Pink", 244, 114, 182),
        ("Blush", 245, 198, 203),
        ("Coral", 248, 113, 113),
        ("Red", 220, 38, 38),
        ("Crimson", 165, 28, 48),
        ("Burgundy", 109, 26, 42),
        ("Maroon", 128, 0, 32),
        ("Orange", 234, 88, 12),
        ("Rust", 183, 65, 14),
        ("Mustard", 212, 160, 23),
        ("Yellow", 234, 179, 8),
        ("Light Grey", 209, 213, 219),
        ("Heather Grey", 156, 163, 175),
        ("Slate Grey", 100, 116, 139),
        ("Dark Grey", 75, 85, 99)
    };

    public static string ResolveClosestColorName(string? hexCode)
    {
        if (string.IsNullOrWhiteSpace(hexCode))
        {
            return "Custom Color";
        }

        var cleaned = hexCode.Trim().TrimStart('#');
        if (cleaned.Length != 6
            || !int.TryParse(cleaned[0..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r)
            || !int.TryParse(cleaned[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g)
            || !int.TryParse(cleaned[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
        {
            return "Custom Color";
        }

        var bestName = NamedPalette[0].Name;
        var bestDistance = double.MaxValue;

        foreach (var entry in NamedPalette)
        {
            var dr = r - entry.R;
            var dg = g - entry.G;
            var db = b - entry.B;
            var distance = (dr * dr) + (dg * dg) + (db * db);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestName = entry.Name;
            }
        }

        return bestName;
    }
}
