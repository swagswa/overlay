using System;
using System.Drawing;
using System.Windows.Forms;

namespace GlassOverlay
{
    // ======================================================================
    //  THIS IS THE FILE YOU EDIT.
    //
    //  1) In the constructor, add menu entries:
    //       menu.Section("Title");                       collapsible group header
    //       menu.Toggle("Name", on, Keys.F5);            on/off       -> .On
    //       menu.Slider("Name", min, max, value, step);  number       -> .Value
    //       menu.Choice("Name", "A", "B", "C");          pick one     -> .Index / .Text
    //       menu.Button("Name", () => { ... });          pill button that runs an action
    //     Optional: entry.Changed = () => { ... };       react to a change
    //
    //  2) In Draw(), use those values to draw. Canvas helpers:
    //       c.Text, c.Fill, c.Stroke, c.Circle, c.Ring, c.Line, c.Surface
    //       c.S(px) scales a size for high-DPI screens.
    // ======================================================================
    internal sealed class Features
    {
        readonly Toggle crosshair;
        readonly Choice crosshairStyle;
        readonly Slider crosshairSize;
        readonly Choice crosshairColor;
        readonly Toggle clock;
        readonly Choice theme;

        static readonly Color[] Colors =
        {
            Color.FromArgb(255, 255, 255, 255),
            Color.FromArgb(255, 52, 199, 89),
            Color.FromArgb(255, 0, 122, 255),
            Color.FromArgb(255, 255, 59, 48),
        };

        public Features(Menu menu)
        {
            menu.Title = "Overlay";

            menu.Section("Crosshair");
            crosshair = menu.Toggle("Show", true, Keys.F6);
            crosshairStyle = menu.Choice("Style", "Dot", "Cross", "Circle");
            crosshairSize = menu.Slider("Size", 2, 20, 8);
            crosshairColor = menu.Choice("Color", "White", "Green", "Blue", "Red");

            menu.Section("Interface");
            clock = menu.Toggle("Clock", true);
            theme = menu.Choice("Theme", "Dark", "Light");
            theme.Changed = () => Theme.Current = theme.Index == 0 ? Theme.Dark : Theme.Light;
            menu.Button("Reset to defaults", menu.ResetAll);
        }

        // Called whenever the overlay redraws. (0,0) is the top-left of the target window.
        public void Draw(Canvas c)
        {
            if (crosshair.On) DrawCrosshair(c);
            if (clock.On) DrawClock(c);
        }

        void DrawCrosshair(Canvas c)
        {
            float x = c.CenterX, y = c.CenterY;
            float size = c.S(crosshairSize.Value);
            Color color = Colors[crosshairColor.Index];
            Color outline = Color.FromArgb(120, 0, 0, 0);

            switch (crosshairStyle.Text)
            {
                case "Dot":
                    c.Circle(x, y, size * 0.35f + c.S(1f), outline);
                    c.Circle(x, y, size * 0.35f, color);
                    break;
                case "Cross":
                    float gap = c.S(3f);
                    foreach (var pass in new[] { outline, color })
                    {
                        float w = pass == outline ? c.S(3.5f) : c.S(1.5f);
                        c.Line(x - size, y, x - gap, y, pass, w);
                        c.Line(x + gap, y, x + size, y, pass, w);
                        c.Line(x, y - size, x, y - gap, pass, w);
                        c.Line(x, y + gap, x, y + size, pass, w);
                    }
                    break;
                case "Circle":
                    c.Ring(x, y, size, outline, c.S(3f));
                    c.Ring(x, y, size, color, c.S(1.5f));
                    break;
            }
        }

        void DrawClock(Canvas c)
        {
            string text = DateTime.Now.ToString("HH:mm");
            float w = c.Measure(text, 12.5f) + c.S(22f);
            float h = c.S(28f);
            var r = new RectangleF(c.Width - c.S(20f) - w, c.S(20f), w, h);
            c.Surface(r, c.S(8f));
            c.TextCenter(text, r.X + w / 2f, r.Y + h / 2f, 12.5f, c.T.Text);
        }
    }
}
