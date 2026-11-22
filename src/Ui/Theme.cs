using System.Drawing;

namespace GlassOverlay
{
    // All colors and sizes live here. Tweak a value, rebuild, done.
    internal sealed class Theme
    {
        public Color Surface;          // menu / pill background
        public Color Hairline;         // 1px borders and dividers
        public Color Text;             // primary text
        public Color TextDim;          // secondary text, section titles, hints
        public Color Selection;        // highlighted row fill
        public Color SelectionBorder;  // highlighted row border
        public Color Track;            // switch / slider track when off
        public Color On;               // switch on, slider fill, filled button
        public Color OnText;           // text on top of the `On` color
        public Color KnobOn;           // switch knob when on
        public Color KnobOff;          // switch knob when off

        public static readonly Theme Dark = new Theme
        {
            Surface = Color.FromArgb(246, 30, 30, 30),
            Hairline = Color.FromArgb(255, 48, 48, 48),
            Text = Color.FromArgb(255, 232, 232, 232),
            TextDim = Color.FromArgb(255, 140, 140, 140),
            Selection = Color.FromArgb(255, 44, 44, 44),
            SelectionBorder = Color.FromArgb(255, 66, 66, 66),
            Track = Color.FromArgb(255, 58, 58, 58),
            On = Color.FromArgb(255, 232, 232, 232),
            OnText = Color.FromArgb(255, 24, 24, 24),
            KnobOn = Color.FromArgb(255, 30, 30, 30),
            KnobOff = Color.FromArgb(255, 150, 150, 150),
        };

        public static readonly Theme Light = new Theme
        {
            Surface = Color.FromArgb(246, 250, 250, 250),
            Hairline = Color.FromArgb(255, 228, 228, 228),
            Text = Color.FromArgb(255, 24, 24, 24),
            TextDim = Color.FromArgb(255, 120, 120, 120),
            Selection = Color.FromArgb(255, 239, 239, 239),
            SelectionBorder = Color.FromArgb(255, 220, 220, 220),
            Track = Color.FromArgb(255, 222, 222, 222),
            On = Color.FromArgb(255, 24, 24, 24),
            OnText = Color.FromArgb(255, 250, 250, 250),
            KnobOn = Color.FromArgb(255, 250, 250, 250),
            KnobOff = Color.FromArgb(255, 255, 255, 255),
        };

        // Active theme and UI scale (scale is picked from screen height at startup).
        public static Theme Current = Dark;
        public static float Scale = 1f;

        // Layout, in unscaled pixels.
        public const float MenuX = 20f;
        public const float MenuY = 20f;
        public const float MenuWidth = 264f;
        public const float Padding = 14f;
        public const float HeaderHeight = 42f;
        public const float RowHeight = 32f;
        public const float SectionHeight = 32f;
        public const float Radius = 10f;
        public const float FontSize = 13f;
        public const string Font = "Segoe UI";
        public const string FontBold = "Segoe UI Semibold";
    }
}
