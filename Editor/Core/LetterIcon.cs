using System.Collections.Generic;
using UnityEngine;

namespace KoSeongBoy.UnityUtils
{
    // Generates a rounded badge texture with the character cut out of it. Tinted white, so it takes any color.
    public static class LetterIcon
    {
        private const int Size = 32;
        private const int Scale = 3;

        private static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
        {
            ['0'] = "01110 10001 10011 10101 11001 10001 01110",
            ['1'] = "00100 01100 00100 00100 00100 00100 01110",
            ['2'] = "01110 10001 00001 00010 00100 01000 11111",
            ['3'] = "11110 00001 00001 01110 00001 00001 11110",
            ['4'] = "00010 00110 01010 10010 11111 00010 00010",
            ['5'] = "11111 10000 11110 00001 00001 10001 01110",
            ['6'] = "01110 10000 10000 11110 10001 10001 01110",
            ['7'] = "11111 00001 00010 00100 01000 01000 01000",
            ['8'] = "01110 10001 10001 01110 10001 10001 01110",
            ['9'] = "01110 10001 10001 01111 00001 00001 01110",
            ['A'] = "01110 10001 10001 11111 10001 10001 10001",
            ['B'] = "11110 10001 10001 11110 10001 10001 11110",
            ['C'] = "01110 10001 10000 10000 10000 10001 01110",
            ['D'] = "11110 10001 10001 10001 10001 10001 11110",
            ['E'] = "11111 10000 10000 11110 10000 10000 11111",
            ['F'] = "11111 10000 10000 11110 10000 10000 10000",
            ['G'] = "01110 10001 10000 10111 10001 10001 01111",
            ['H'] = "10001 10001 10001 11111 10001 10001 10001",
            ['I'] = "01110 00100 00100 00100 00100 00100 01110",
            ['J'] = "00111 00010 00010 00010 00010 10010 01100",
            ['K'] = "10001 10010 10100 11000 10100 10010 10001",
            ['L'] = "10000 10000 10000 10000 10000 10000 11111",
            ['M'] = "10001 11011 10101 10101 10001 10001 10001",
            ['N'] = "10001 11001 10101 10011 10001 10001 10001",
            ['O'] = "01110 10001 10001 10001 10001 10001 01110",
            ['P'] = "11110 10001 10001 11110 10000 10000 10000",
            ['Q'] = "01110 10001 10001 10001 10101 10010 01101",
            ['R'] = "11110 10001 10001 11110 10100 10010 10001",
            ['S'] = "01111 10000 10000 01110 00001 00001 11110",
            ['T'] = "11111 00100 00100 00100 00100 00100 00100",
            ['U'] = "10001 10001 10001 10001 10001 10001 01110",
            ['V'] = "10001 10001 10001 10001 01010 01010 00100",
            ['W'] = "10001 10001 10001 10101 10101 11011 10001",
            ['X'] = "10001 10001 01010 00100 01010 10001 10001",
            ['Y'] = "10001 10001 01010 00100 00100 00100 00100",
            ['Z'] = "11111 00001 00010 00100 01000 10000 11111",
        };

        public const string Prefix = "Letter:";
        public const string Characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        public static Texture2D Create(char c)
        {
            if (!Glyphs.TryGetValue(c, out var glyph)) return null;
            glyph = glyph.Replace(" ", string.Empty);

            var pixels = new Color32[Size * Size];
            const int radius = 7;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                pixels[y * Size + x] = InsideRoundedRect(x, y, radius) ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);

            int gw = 5 * Scale, gh = 7 * Scale;
            int ox = (Size - gw) / 2, oy = (Size - gh) / 2;
            for (int gy = 0; gy < 7; gy++)
            for (int gx = 0; gx < 5; gx++)
            {
                if (glyph[gy * 5 + gx] != '1') continue;
                for (int sy = 0; sy < Scale; sy++)
                for (int sx = 0; sx < Scale; sx++)
                {
                    // Texture rows run bottom-up, so flip the glyph vertically.
                    int px = ox + gx * Scale + sx;
                    int py = oy + (6 - gy) * Scale + sy;
                    pixels[py * Size + px] = new Color32(0, 0, 0, 0);
                }
            }

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static bool InsideRoundedRect(int x, int y, int r)
        {
            int cx = Mathf.Clamp(x, r, Size - 1 - r);
            int cy = Mathf.Clamp(y, r, Size - 1 - r);
            int dx = x - cx, dy = y - cy;
            return dx * dx + dy * dy <= r * r;
        }
    }
}
