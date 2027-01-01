using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Raylib_cs;

namespace NCoreEngine.Core
{
    public static class EngineTheme
    {
        public static bool IsDark { get; set; } = true;
        public static Font UiFont { get; private set; }

        public static Color BgWindow => IsDark ? new Color(12, 14, 19, 255) : new Color(236, 240, 246, 255);
        public static Color BgPanel => IsDark ? new Color(19, 22, 29, 255) : new Color(246, 248, 252, 255);
        public static Color BgCard => IsDark ? new Color(26, 30, 39, 255) : new Color(230, 235, 243, 255);
        public static Color BgHeader => IsDark ? new Color(15, 17, 23, 255) : new Color(222, 228, 238, 255);
        public static Color Border => IsDark ? new Color(46, 53, 68, 255) : new Color(188, 196, 210, 255);
        public static Color TextMain => IsDark ? new Color(242, 245, 251, 255) : new Color(20, 24, 32, 255);
        public static Color TextMuted => IsDark ? new Color(142, 152, 170, 255) : new Color(92, 102, 118, 255);
        public static Color Amber => new(255, 148, 36, 255);
        public static Color AmberLight => new(255, 192, 92, 255);
        public static Color Danger => new(225, 68, 74, 255);
        public static Color Success => new(62, 205, 132, 255);

        public static void LoadFonts()
        {
            string path = @"C:\Windows\Fonts\segoeui.ttf";
            if (!File.Exists(path)) path = @"C:\Windows\Fonts\arial.ttf";
            if (!File.Exists(path)) return;

            var cps = new List<int>();
            for (int i = 32; i <= 126; i++) cps.Add(i);
            for (int i = 0x0400; i <= 0x04FF; i++) cps.Add(i);
            cps.AddRange(new[] { 0x00A9, 0x2013, 0x2014, 0x2022, 0x25B6, 0x25A0, 0x00B0, 0x2192, 0x2713 });

            int[] arr = cps.ToArray();
            UiFont = Raylib.LoadFontEx(path, 32, arr, arr.Length);
            Raylib.SetTextureFilter(UiFont.Texture, TextureFilter.Bilinear);
        }

        public static void UnloadFonts()
        {
            if (UiFont.GlyphCount > 0) Raylib.UnloadFont(UiFont);
        }

        public static void DrawText(string text, int x, int y, int size, Color color)
        {
            if (UiFont.GlyphCount > 0)
                Raylib.DrawTextEx(UiFont, text, new Vector2(x, y), size + 2, 1f, color);
            else
                Raylib.DrawText(text, x, y, size, color);
        }

        public static int MeasureText(string text, int size)
        {
            if (UiFont.GlyphCount > 0)
                return (int)Raylib.MeasureTextEx(UiFont, text, size + 2, 1f).X;
            return Raylib.MeasureText(text, size);
        }

        public static bool DrawButton(Rectangle r, string label, bool active = false, Color? customBorder = null)
        {
            bool hover = Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), r);
            Color fill = active
                ? new Color(255, 148, 36, 48)
                : (hover ? new Color(255, 148, 36, 26) : BgCard);
            Color bCol = customBorder ?? (active || hover ? Amber : Border);
            Color tCol = active ? Amber : TextMain;

            Raylib.DrawRectangleRounded(r, 0.24f, 6, fill);
            Raylib.DrawRectangleRoundedLines(r, 0.24f, 6, (hover || active) ? 1.5f : 1f, bCol);

            int tw = MeasureText(label, 12);
            DrawText(label, (int)(r.X + (r.Width - tw) / 2), (int)(r.Y + (r.Height - 14) / 2), 12, tCol);
            return hover && Raylib.IsMouseButtonPressed(MouseButton.Left);
        }
    }
}
