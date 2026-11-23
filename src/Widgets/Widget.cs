using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace GlassOverlay
{
    // Base for on-screen widgets (windows, notifications, watermark...).
    internal abstract class Widget
    {
        public string Name;          // used to save the position of draggable widgets
        public bool Visible = true;  // switch the widget on/off from code
        public Func<bool> ShowIf;    // optional extra condition, e.g. () => myToggle.On

        // Position in unscaled pixels. Negative X counts from the right edge, negative Y from the bottom.
        public PointF Position;

        public RectangleF Bounds { get; protected set; } // last drawn area (screen pixels)
        public virtual bool Draggable { get { return false; } }

        public bool IsShown { get { return Visible && (ShowIf == null || ShowIf()); } }

        public abstract void Draw(Canvas c);
        public virtual bool Update(float dt) { return false; } // true while animating

        // Top-left corner for a widget of the given size, honoring right/bottom anchoring.
        protected PointF Place(Canvas c, float w, float h)
        {
            float x = Position.X >= 0 ? c.S(Position.X) : c.Width - c.S(-Position.X) - w;
            float y = Position.Y >= 0 ? c.S(Position.Y) : c.Height - c.S(-Position.Y) - h;
            return new PointF(x, y);
        }

        internal void Hide() { Bounds = RectangleF.Empty; }
    }

    // Holds all widgets: drawing, animation, dragging and saving positions.
    internal sealed class Widgets
    {
        public readonly List<Widget> All = new List<Widget>();

        Widget dragging;
        PointF dragOffset;
        SizeF canvas;

        public T Add<T>(T widget) where T : Widget
        {
            All.Add(widget);
            return widget;
        }

        // ---------- ready-made widgets ----------

        public InfoWindow Window(string title, float x, float y)
        {
            return Add(new InfoWindow { Title = title, Name = title, Position = new PointF(x, y) });
        }

        public KeybindList Keybinds(Menu menu, float x, float y)
        {
            return Add(new KeybindList(menu) { Name = "Keybinds", Position = new PointF(x, y) });
        }

        public Notifications Notifications(Menu followMenu = null)
        {
            var n = Add(new Notifications { Name = "Notifications", Position = new PointF(-20, -20) });
            if (followMenu != null) n.Follow(followMenu);
            return n;
        }

        public Watermark Watermark(string title)
        {
            return Add(new Watermark { Title = title, Name = "Watermark", Position = new PointF(-20, 20) });
        }

        // ---------- loop ----------

        public bool Update(float dt)
        {
            bool moving = false;
            foreach (var w in All) moving |= w.Update(dt);
            return moving;
        }

        public void Draw(Canvas c)
        {
            canvas = new SizeF(c.Width, c.Height);
            foreach (var w in All)
            {
                if (w.IsShown) w.Draw(c);
                else w.Hide();
            }
        }

        // ---------- mouse dragging ----------

        public bool IsDragging { get { return dragging != null; } }

        public bool MouseDown(PointF p)
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var w = All[i];
                if (w.Draggable && w.IsShown && w.Bounds.Contains(p))
                {
                    dragging = w;
                    dragOffset = new PointF(p.X - w.Bounds.X, p.Y - w.Bounds.Y);
                    return true;
                }
            }
            return false;
        }

        public void MouseMove(PointF p)
        {
            if (dragging == null) return;
            var b = dragging.Bounds;
            float x = Math.Max(0, Math.Min(canvas.Width - b.Width, p.X - dragOffset.X));
            float y = Math.Max(0, Math.Min(canvas.Height - b.Height, p.Y - dragOffset.Y));
            dragging.Position = new PointF(x / Theme.Scale, y / Theme.Scale);
        }

        public void MouseUp()
        {
            dragging = null;
        }

        // ---------- saving ----------

        public void Export(IDictionary<string, string> values)
        {
            foreach (var w in All)
                if (w.Draggable && w.Name != null)
                    values["Widget/" + w.Name] = w.Position.X.ToString("0", CultureInfo.InvariantCulture) + ","
                                                + w.Position.Y.ToString("0", CultureInfo.InvariantCulture);
        }

        public void Import(IDictionary<string, string> values)
        {
            foreach (var w in All)
            {
                string v;
                if (!w.Draggable || w.Name == null || !values.TryGetValue("Widget/" + w.Name, out v)) continue;
                var parts = v.Split(',');
                float x, y;
                if (parts.Length == 2
                    && float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                    && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y))
                    w.Position = new PointF(x, y);
            }
        }
    }
}
