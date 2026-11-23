using System.Collections.Generic;
using System.Drawing;

namespace GlassOverlay
{
    // Toasts in the bottom-right corner.
    //   notifications.Show("Saved");                 from your code
    //   notifications.Show("Aim", "Switched to Head");
    // Created with widgets.Notifications(menu) it also reports every menu change.
    internal sealed class Notifications : Widget
    {
        public float Life = 2.5f;   // seconds on screen
        public int Max = 4;         // older toasts are dropped

        const float Fade = 0.25f;

        sealed class Toast
        {
            public string Title, Text;
            public float Age, Slot;
            public bool Placed;
        }

        readonly List<Toast> toasts = new List<Toast>();

        public void Show(string title, string text = null)
        {
            if (toasts.Count >= Max) toasts.RemoveAt(0);
            toasts.Add(new Toast { Title = title, Text = text });
        }

        public void Follow(Menu menu)
        {
            menu.ItemChanged += it =>
            {
                string state = it.Describe();
                if (state != null && IsShown) Show(it.Label, state);
            };
        }

        public override bool Update(float dt)
        {
            toasts.RemoveAll(t => t.Age > Life + Fade);
            for (int i = 0; i < toasts.Count; i++)
            {
                var t = toasts[i];
                float slot = toasts.Count - 1 - i; // newest at the bottom
                t.Slot = t.Placed ? Anim.To(t.Slot, slot, dt, 16f) : slot;
                t.Placed = true;
                t.Age += dt;
            }
            return toasts.Count > 0;
        }

        public override void Draw(Canvas c)
        {
            float w = c.S(240f), gap = c.S(8f);
            foreach (var t in toasts)
            {
                float h = c.S(t.Text != null ? 50f : 34f);
                float enter = Anim.OutCubic(t.Age / Fade);
                float exit = t.Age > Life ? Anim.OutCubic((t.Age - Life) / Fade) : 0f;
                float opacity = enter * (1f - exit);

                var pos = Place(c, w, h);
                float x = pos.X + (1f - enter) * c.S(16f) + exit * c.S(16f);
                float y = pos.Y - t.Slot * (c.S(50f) + gap);
                var r = new RectangleF(x, y, w, h);
                var toast = t;
                c.Layer(new RectangleF(r.X - c.S(6f), r.Y - c.S(6f), r.Width + c.S(12f), r.Height + c.S(14f)), opacity,
                    lc => DrawToast(lc, r, toast));
            }
        }

        static void DrawToast(Canvas c, RectangleF r, Toast t)
        {
            float pad = c.S(12f);
            c.Surface(r, c.S(10f));
            if (t.Text == null)
            {
                c.Text(t.Title, r.X + pad, r.Y + r.Height / 2f, 12.5f, c.T.Text, true);
                return;
            }
            c.Text(t.Title, r.X + pad, r.Y + c.S(17f), 12.5f, c.T.Text, true);
            c.Text(t.Text, r.X + pad, r.Y + c.S(34f), 12f, c.T.TextDim);
        }
    }
}
