using System;
using System.Drawing;
using System.Windows.Forms;

namespace GlassOverlay
{
    // ======================================================================
    //  THIS IS THE FILE YOU EDIT.
    //
    //  1) Menu entries (constructor):
    //       menu.Section("Title");                       collapsible group header
    //       menu.Toggle("Name", on, Keys.F5);            on/off       -> .On
    //       menu.Slider("Name", min, max, value, step);  number       -> .Value
    //       menu.Choice("Name", "A", "B", "C");          pick one     -> .Index / .Text
    //       menu.Button("Name", () => { ... });          pill button that runs an action
    //     React to a change right away:  entry.Changed = () => { ... };
    //
    //  2) Widgets (constructor). Remove a line to drop a widget, set .Visible = false to hide it,
    //     or tie it to a menu toggle with .ShowIf = () => toggle.On
    //       widgets.Watermark("Title");                  title + clock, top-right
    //       widgets.Window("Title", x, y).Line(...);     draggable window with "label  value" lines
    //       widgets.Keybinds(menu, x, y);                list of entries that have hotkeys
    //       widgets.Notifications(menu);                 toasts on every menu change; .Show("text") from code
    //     Positions are in pixels; negative x/y count from the right/bottom edge.
    //
    //  3) Update(): your logic, runs ~60 times per second even when the menu is hidden.
    //
    //  4) Draw(): custom drawing. Canvas helpers:
    //       c.Text, c.TextRight, c.TextCenter, c.Fill, c.Stroke, c.Circle, c.Ring, c.Line, c.Surface
    //       c.S(px) scales a size for high-DPI screens.
    //
    //  Menu values and window positions are saved to overlay.ini automatically (see Config.cs).
    // ======================================================================
    internal sealed class Features
    {
        readonly Toggle crosshair;
        readonly Choice crosshairStyle;
        readonly Slider crosshairSize;
        readonly Choice crosshairColor;
        readonly Toggle timer;
        readonly Notifications notifications;

        float timerSeconds;

        static readonly Color[] Colors =
        {
            Color.FromArgb(255, 255, 255, 255),
            Color.FromArgb(255, 52, 199, 89),
            Color.FromArgb(255, 0, 122, 255),
            Color.FromArgb(255, 255, 59, 48),
        };

        public Features(Menu menu, Widgets widgets)
        {
            menu.Title = "Overlay";

            // ----- menu -----
            menu.Section("Crosshair");
            crosshair = menu.Toggle("Show", true, Keys.F6);
            crosshairStyle = menu.Choice("Style", "Dot", "Cross", "Circle");
            crosshairSize = menu.Slider("Size", 2, 20, 8);
            crosshairColor = menu.Choice("Color", "White", "Green", "Blue", "Red");

            menu.Section("Session");
            timer = menu.Toggle("Timer", false, Keys.F7);
            menu.Button("Reset timer", () =>
            {
                timerSeconds = 0;
                notifications.Show("Timer reset");
            });

            menu.Section("Widgets");
            var showWatermark = menu.Toggle("Watermark", true);
            var showSession = menu.Toggle("Session window", true);
            var showKeybinds = menu.Toggle("Keybinds", true);
            var showToasts = menu.Toggle("Notifications", true);

            menu.Section("Interface");
            var theme = menu.Choice("Theme", "Dark", "Light");
            theme.Changed = () => Theme.Current = theme.Index == 0 ? Theme.Dark : Theme.Light;
            menu.Button("Reset to defaults", menu.ResetAll);

            // ----- widgets -----
            widgets.Watermark("Overlay").ShowIf = () => showWatermark.On;

            var session = widgets.Window("Session", -20, 64);
            session.Line("Time", () => TimeSpan.FromSeconds(timerSeconds).ToString(@"mm\:ss"), () => timer.On);
            session.Line("Crosshair", () => crosshair.On ? crosshairStyle.Text : "Off", () => crosshair.On);
            session.ShowIf = () => showSession.On;

            widgets.Keybinds(menu, -20, 166).ShowIf = () => showKeybinds.On;

            notifications = widgets.Notifications(menu);
            notifications.ShowIf = () => showToasts.On;
        }

        // Your logic. dt = seconds since the previous call.
        // Return true if something on screen changed and must be redrawn right now
        // (the overlay also redraws on its own once per second and after every input).
        public bool Update(float dt)
        {
            if (timer.On) timerSeconds += dt;
            return false;
        }

        // Custom drawing, called on every redraw. (0,0) is the top-left of the game window.
        public void Draw(Canvas c)
        {
            if (crosshair.On) DrawCrosshair(c);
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
    }
}
