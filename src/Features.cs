using System;
using System.Drawing;
using System.Windows.Forms;

namespace GlassOverlay
{
    // ======================================================================
    //  THIS IS THE FILE YOU EDIT.
    //
    //  1) Constructor: add menu entries.
    //       menu.Section("Title");                       collapsible group header
    //       menu.Toggle("Name", on, Keys.F5);            on/off       -> .On
    //       menu.Slider("Name", min, max, value, step);  number       -> .Value
    //       menu.Choice("Name", "A", "B", "C");          pick one     -> .Index / .Text
    //       menu.Button("Name", () => { ... });          pill button that runs an action
    //     React to a change right away:
    //       entry.Changed = () => { ... };
    //
    //  2) Update(): your logic, runs ~60 times per second even when the menu is hidden.
    //
    //  3) Draw(): draw whatever your entries control. Canvas helpers:
    //       c.Text, c.TextRight, c.TextCenter, c.Fill, c.Stroke, c.Circle, c.Ring, c.Line, c.Surface
    //       c.S(px) scales a size for high-DPI screens.
    //
    //  Values are saved to overlay.ini automatically (see Config.cs).
    // ======================================================================
    internal sealed class Features
    {
        readonly Toggle crosshair;
        readonly Choice crosshairStyle;
        readonly Slider crosshairSize;
        readonly Choice crosshairColor;
        readonly Toggle timer;
        readonly Toggle clock;
        readonly Choice theme;

        float timerSeconds;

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

            menu.Section("Session");
            timer = menu.Toggle("Timer", false, Keys.F7);
            menu.Button("Reset timer", () => timerSeconds = 0);

            menu.Section("Interface");
            clock = menu.Toggle("Clock", true);
            theme = menu.Choice("Theme", "Dark", "Light");
            theme.Changed = () => Theme.Current = theme.Index == 0 ? Theme.Dark : Theme.Light;
            menu.Button("Reset to defaults", menu.ResetAll);
        }

        // Your logic. dt = seconds since the previous call.
        // Return true if something on screen changed and must be redrawn right now
        // (the overlay also redraws on its own once per second and after every key press).
        public bool Update(float dt)
        {
            if (timer.On) timerSeconds += dt;
            return false;
        }

        // Called whenever the overlay redraws. (0,0) is the top-left of the game window.
        public void Draw(Canvas c)
        {
            if (crosshair.On) DrawCrosshair(c);
            float y = c.S(20f);
            if (clock.On) y = Pill(c, DateTime.Now.ToString("HH:mm"), y);
            if (timer.On) Pill(c, TimeSpan.FromSeconds(timerSeconds).ToString(@"mm\:ss"), y);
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

        // Small info pill in the top-right corner. Returns the y for the next pill below it.
        float Pill(Canvas c, string text, float y)
        {
            float w = c.Measure(text, 12.5f) + c.S(22f);
            float h = c.S(28f);
            var r = new RectangleF(c.Width - c.S(20f) - w, y, w, h);
            c.Surface(r, c.S(8f));
            c.TextCenter(text, r.X + w / 2f, r.Y + h / 2f, 12.5f, c.T.Text);
            return y + h + c.S(8f);
        }
    }
}
