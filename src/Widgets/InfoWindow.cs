using System;
using System.Collections.Generic;
using System.Drawing;

namespace GlassOverlay
{
    // Small draggable window: a title and "label ... value" lines.
    //   var w = widgets.Window("Stats", -20, 70);
    //   w.Line("Kills", () => kills.ToString());
    //   w.Line("Mode", () => mode.Text, () => enabled.On);   // third arg: dim the line when false
    //   w.Line("Plain text line");
    internal class InfoWindow : Widget
    {
        public string Title;
        public float MinWidth = 180f;

        protected sealed class Row
        {
            public Func<string> Label;
            public Func<string> Value;
            public Func<bool> Active;
        }

        protected readonly List<Row> Rows = new List<Row>();

        public override bool Draggable { get { return true; } }

        public InfoWindow Line(string label, Func<string> value, Func<bool> active = null)
        {
            Rows.Add(new Row { Label = () => label, Value = value, Active = active });
            return this;
        }

        public InfoWindow Line(string text)
        {
            Rows.Add(new Row { Label = () => text });
            return this;
        }

        public override void Draw(Canvas c)
        {
            float pad = c.S(12f), headH = c.S(32f), rowH = c.S(24f);
            int n = Rows.Count;
            var labels = new string[n];
            var values = new string[n];

            float w = Math.Max(c.S(MinWidth), c.Measure(Title, 12.5f, true) + pad * 2);
            for (int i = 0; i < n; i++)
            {
                labels[i] = Rows[i].Label();
                values[i] = Rows[i].Value != null ? Rows[i].Value() : null;
                float need = pad * 2 + c.Measure(labels[i], 12.5f) + (values[i] != null ? c.Measure(values[i], 12f) + c.S(24f) : 0f);
                w = Math.Max(w, need);
            }
            float h = headH + n * rowH + c.S(n > 0 ? 6f : 0f);

            var pos = Place(c, w, h);
            var r = new RectangleF(pos.X, pos.Y, w, h);
            Bounds = r;

            c.Surface(r, c.S(10f));
            c.Text(Title, r.X + pad, r.Y + headH / 2f, 12.5f, c.T.Text, true);
            if (n > 0) c.Line(r.X, r.Y + headH, r.Right, r.Y + headH, c.T.Hairline, 1f);

            for (int i = 0; i < n; i++)
            {
                float cy = r.Y + headH + c.S(3f) + i * rowH + rowH / 2f;
                bool active = Rows[i].Active == null || Rows[i].Active();
                c.Text(labels[i], r.X + pad, cy, 12.5f, active ? c.T.Text : c.T.TextDim);
                if (values[i] != null) c.TextRight(values[i], r.Right - pad, cy, 12f, c.T.TextDim);
            }
        }
    }

    // Lists every menu entry that has a hotkey. Toggles that are off are dimmed.
    internal sealed class KeybindList : InfoWindow
    {
        readonly Menu menu;

        public KeybindList(Menu menu)
        {
            this.menu = menu;
            Title = "Keybinds";
            MinWidth = 180f;
        }

        public override void Draw(Canvas c)
        {
            Rows.Clear();
            foreach (var it in menu.Items)
            {
                if (it.Hotkey == System.Windows.Forms.Keys.None) continue;
                var item = it;
                var toggle = it as Toggle;
                Rows.Add(new Row
                {
                    Label = () => item.Label,
                    Value = () => item.Hotkey.ToString(),
                    Active = toggle != null ? (Func<bool>)(() => toggle.On) : null,
                });
            }
            base.Draw(c);
        }
    }

    // Title and clock in a pill, top-right by default.
    internal sealed class Watermark : Widget
    {
        public string Title;
        public bool ShowTime = true;

        public override void Draw(Canvas c)
        {
            string time = DateTime.Now.ToString("HH:mm");
            float pad = c.S(12f), gap = c.S(10f);
            float tw = c.Measure(Title, 12.5f, true);
            float w = pad * 2 + tw + (ShowTime ? gap * 2 + c.Measure(time, 12.5f) : 0f);
            float h = c.S(28f);
            var pos = Place(c, w, h);
            var r = new RectangleF(pos.X, pos.Y, w, h);
            Bounds = r;

            float cy = r.Y + h / 2f;
            c.Surface(r, c.S(8f));
            c.Text(Title, r.X + pad, cy, 12.5f, c.T.Text, true);
            if (ShowTime)
            {
                float sx = r.X + pad + tw + gap;
                c.Line(sx, cy - c.S(6f), sx, cy + c.S(6f), c.T.Hairline, 1f);
                c.Text(time, sx + gap, cy, 12.5f, c.T.TextDim);
            }
        }
    }
}
