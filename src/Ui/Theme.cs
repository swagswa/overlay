using System.Drawing;

namespace GlassOverlay
{
    // All colors and sizes live here. Tweak a value, rebuild, done.
    internal sealed class Theme
    {
        public Color Surface;      // menu / pill background
        public Color Hairline;     // 1px border around surfaces
        public Color Text;         // primary text
        public Color TextDim;      // secondary text, section titles, hints
        public Color Selection;    // highlighted row
        public Color Track;        // toggle / slider track when off
        public Color Knob;         // toggle / slider knob
        public Color Accent;       // toggle on, slider fill, buttons

        public static readonly Theme Light = new Theme
        {
            Surface = Color.FromArgb(242, 251, 251, 253),
            Hairline = Color.FromArgb(22, 0, 0, 0),
            Text = Color.FromArgb(255, 29, 29, 31),
            TextDim = Color.FromArgb(255, 134, 134, 139),
            Selection = Color.FromArgb(14, 0, 0, 0),
            Track = Color.FromArgb(255, 229, 229, 234),
            Knob = Color.White,
            Accent = Color.FromArgb(255, 0, 122, 255),
        };

        public static readonly Theme Dark = new Theme
        {
            Surface = Color.FromArgb(235, 36, 36, 38),
            Hairline = Color.FromArgb(30, 255, 255, 255),
            Text = Color.FromArgb(255, 245, 245, 247),
            TextDim = Color.FromArgb(255, 142, 142, 147),
            Selection = Color.FromArgb(18, 255, 255, 255),
            Track = Color.FromArgb(255, 58, 58, 60),
            Knob = Color.White,
            Accent = Color.FromArgb(255, 10, 132, 255),
        };

        // Active theme and UI scale (scale is picked from screen height at startup).
        public static Theme Current = Light;
        public static float Scale = 1f;

        // Layout, in unscaled pixels.
        public const float MenuX = 24f;
        public const float MenuY = 24f;
        public const float MenuWidth = 280f;
        public const float Padding = 16f;
        public const float RowHeight = 34f;
        public const float SectionHeight = 30f;
        public const float Radius = 14f;
        public const string Font = "Segoe UI";
        public const string FontBold = "Segoe UI Semibold";
    }
}
