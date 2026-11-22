using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace GlassOverlay
{
    // ======================================================================
    // Menu entries. Each entry keeps its own value: read it from Features.
    //   Toggle  -> .On          Slider -> .Value
    //   Choice  -> .Index/.Text Button -> runs an action when pressed
    // Every entry has an optional `Changed` callback.
    // ======================================================================

    internal abstract class MenuItem
    {
        public string Label;
        public Keys Hotkey = Keys.None;   // works even when the menu is hidden
        public Action Changed;            // called after the value changes

        public virtual bool Selectable { get { return true; } }
        public virtual float Height { get { return Theme.RowHeight; } }

        public abstract void Change(int dir);          // Left / Right arrows
        public virtual void Press() { Change(1); }     // Enter or hotkey
        public abstract void Reset();
        public virtual bool Animate(float dt) { return false; } // true while still moving
        public abstract void DrawValue(Canvas c, float right, float cy, bool selected);

        protected void Notify()
        {
            if (Changed != null) Changed();
        }
    }

    internal sealed class Section : MenuItem
    {
        public override bool Selectable { get { return false; } }
        public override float Height { get { return Theme.SectionHeight; } }
        public override void Change(int dir) { }
        public override void Reset() { }
        public override void DrawValue(Canvas c, float right, float cy, bool selected) { }
    }

    internal sealed class Toggle : MenuItem
    {
        public bool On;
        public bool Default;
        float knob;

        public Toggle(bool on) { On = Default = on; knob = on ? 1f : 0f; }

        public override void Change(int dir) { On = !On; Notify(); }
        public override void Reset() { if (On != Default) { On = Default; Notify(); } }

        public override bool Animate(float dt)
        {
            knob = Anim.To(knob, On ? 1f : 0f, dt);
            return knob != (On ? 1f : 0f);
        }

        public override void DrawValue(Canvas c, float right, float cy, bool selected)
        {
            float w = c.S(38f), h = c.S(22f);
            var track = new RectangleF(right - w, cy - h / 2f, w, h);
            c.Fill(track, Anim.Mix(c.T.Track, c.T.Accent, knob), h / 2f);

            float d = h - c.S(4f);
            float kx = track.X + c.S(2f) + (w - c.S(4f) - d) * knob + d / 2f;
            c.Circle(kx, cy + c.S(0.8f), d / 2f + c.S(0.5f), Color.FromArgb(28, 0, 0, 0));
            c.Circle(kx, cy, d / 2f, c.T.Knob);
        }
    }

    internal sealed class Slider : MenuItem
    {
        public float Value, Min, Max, Step, Default;
        public string Format = "0";   // "0.0" for one decimal, etc.
        float shown;

        public Slider(float min, float max, float value, float step)
        {
            Min = min; Max = max; Step = step;
            Value = Default = shown = Clamp(value);
        }

        public override void Change(int dir)
        {
            float v = Clamp(Value + dir * Step);
            if (v != Value) { Value = v; Notify(); }
        }

        public override void Press() { }
        public override void Reset() { if (Value != Default) { Value = Default; Notify(); } }

        public override bool Animate(float dt)
        {
            shown = Anim.To(shown, Value, dt, 22f);
            return shown != Value;
        }

        public override void DrawValue(Canvas c, float right, float cy, bool selected)
        {
            float valueW = c.S(30f);
            c.TextRight(Value.ToString(Format), right, cy, 12.5f, selected ? c.T.Text : c.T.TextDim);

            float w = c.S(96f), h = c.S(4f);
            var track = new RectangleF(right - valueW - w, cy - h / 2f, w, h);
            float t = Max > Min ? (shown - Min) / (Max - Min) : 0f;
            c.Fill(track, c.T.Track, h / 2f);
            if (t > 0f) c.Fill(new RectangleF(track.X, track.Y, w * t, h), c.T.Accent, h / 2f);

            float kx = track.X + w * t, r = c.S(7f);
            c.Circle(kx, cy + c.S(0.8f), r + c.S(0.5f), Color.FromArgb(34, 0, 0, 0));
            c.Circle(kx, cy, r, c.T.Knob);
        }

        float Clamp(float v)
        {
            v = (float)Math.Round(v / Step) * Step;
            return v < Min ? Min : (v > Max ? Max : v);
        }
    }

    internal sealed class Choice : MenuItem
    {
        public string[] Options;
        public int Index;
        public int Default;

        public Choice(string[] options) { Options = options; Index = Default = 0; }

        public string Text { get { return Options[Index]; } }

        public override void Change(int dir)
        {
            int n = Options.Length;
            Index = ((Index + dir) % n + n) % n;
            Notify();
        }

        public override void Reset() { if (Index != Default) { Index = Default; Notify(); } }

        public override void DrawValue(Canvas c, float right, float cy, bool selected)
        {
            float chev = c.S(12f);
            Color col = selected ? c.T.Text : c.T.TextDim;
            c.TextRight(Text, right - chev, cy, 13f, col);
            if (selected)
            {
                float lx = right - chev - c.Measure(Text, 13f) - chev / 2f - c.S(3f);
                c.Chevron(lx, cy, -1, c.T.TextDim);
                c.Chevron(right - c.S(3f), cy, 1, c.T.TextDim);
            }
        }
    }

    internal sealed class Button : MenuItem
    {
        public Action OnPress;
        float flash;

        public override void Change(int dir) { Press(); }

        public override void Press()
        {
            flash = 1f;
            if (OnPress != null) OnPress();
            Notify();
        }

        public override void Reset() { }

        public override bool Animate(float dt)
        {
            flash = Anim.To(flash, 0f, dt, 6f);
            return flash > 0f;
        }

        public float Flash { get { return flash; } }

        public override void DrawValue(Canvas c, float right, float cy, bool selected) { }
    }

    // ======================================================================
    // The menu itself: building, keyboard navigation and drawing.
    // ======================================================================

    internal sealed class Menu
    {
        public readonly List<MenuItem> Items = new List<MenuItem>();
        public string Title = "Overlay";
        public bool Visible = true;

        int selected = -1;
        float selTop;   // animated y offset of the highlight (unscaled)
        float fade;     // 0 hidden .. 1 shown

        // ---------- building ----------

        public Section Section(string title)
        {
            return Add(new Section { Label = title.ToUpperInvariant() });
        }

        public Toggle Toggle(string label, bool on = false, Keys hotkey = Keys.None)
        {
            return Add(new Toggle(on) { Label = label, Hotkey = hotkey });
        }

        public Slider Slider(string label, float min, float max, float value, float step = 1f)
        {
            return Add(new Slider(min, max, value, step) { Label = label });
        }

        public Choice Choice(string label, params string[] options)
        {
            return Add(new Choice(options) { Label = label });
        }

        public Button Button(string label, Action onPress, Keys hotkey = Keys.None)
        {
            return Add(new Button { Label = label, OnPress = onPress, Hotkey = hotkey });
        }

        public void ResetAll()
        {
            foreach (var it in Items) it.Reset();
        }

        T Add<T>(T item) where T : MenuItem
        {
            Items.Add(item);
            if (selected < 0 && item.Selectable)
            {
                selected = Items.Count - 1;
                selTop = TopOf(selected);
            }
            return item;
        }

        // ---------- input ----------

        public void Move(int dir)
        {
            if (selected < 0) return;
            int i = selected;
            for (int n = 0; n < Items.Count; n++)
            {
                i = ((i + dir) % Items.Count + Items.Count) % Items.Count;
                if (Items[i].Selectable) { selected = i; return; }
            }
        }

        public void ChangeSelected(int dir)
        {
            if (selected >= 0) Items[selected].Change(dir);
        }

        public void PressSelected()
        {
            if (selected >= 0) Items[selected].Press();
        }

        // ---------- animation ----------

        // Returns true while anything is still moving.
        public bool Update(float dt)
        {
            bool moving = false;
            fade = Anim.To(fade, Visible ? 1f : 0f, dt, 16f);
            moving |= fade != (Visible ? 1f : 0f);
            if (selected >= 0)
            {
                float target = TopOf(selected);
                selTop = Anim.To(selTop, target, dt, 22f);
                moving |= selTop != target;
            }
            foreach (var it in Items) moving |= it.Animate(dt);
            return moving;
        }

        // ---------- drawing ----------

        const float HeaderH = 46f;
        const float FooterH = 34f;

        float TopOf(int index)
        {
            float y = HeaderH;
            for (int i = 0; i < index; i++) y += Items[i].Height;
            return y;
        }

        public void Draw(Canvas c)
        {
            if (fade <= 0f) return;
            float w = c.S(Theme.MenuWidth);
            float h = c.S(TopOf(Items.Count) + FooterH);
            float x = c.S(Theme.MenuX);
            float y = c.S(Theme.MenuY) - (1f - fade) * c.S(8f);
            var panel = new RectangleF(x, y, w, h);
            var bounds = new RectangleF(x - c.S(16f), y - c.S(16f), w + c.S(32f), h + c.S(36f));
            c.Layer(bounds, fade, lc => DrawPanel(lc, panel));
        }

        void DrawPanel(Canvas c, RectangleF r)
        {
            float pad = c.S(Theme.Padding);
            float right = r.Right - pad;
            c.Surface(r, c.S(Theme.Radius));
            c.Text(Title, r.X + pad, r.Y + c.S(26f), 15f, c.T.Text, true);

            if (selected >= 0)
            {
                var hl = new RectangleF(r.X + c.S(8f), r.Y + c.S(selTop + 1f), r.Width - c.S(16f), c.S(Theme.RowHeight - 2f));
                var btn = Items[selected] as Button;
                Color fill = btn != null ? Anim.Mix(c.T.Selection, Anim.Alpha(c.T.Accent, 0.22f), btn.Flash) : c.T.Selection;
                c.Fill(hl, fill, c.S(8f));
            }

            float top = r.Y + c.S(HeaderH);
            for (int i = 0; i < Items.Count; i++)
            {
                var it = Items[i];
                float ih = c.S(it.Height);
                if (it is Section)
                {
                    c.Text(it.Label, r.X + pad, top + ih - c.S(9f), 10.5f, c.T.TextDim, true);
                }
                else
                {
                    float cy = top + ih / 2f;
                    bool sel = i == selected;
                    Color labelColor = it is Button ? c.T.Accent : c.T.Text;
                    c.Text(it.Label, r.X + pad, cy, 13f, labelColor);
                    if (it.Hotkey != Keys.None)
                    {
                        float lx = r.X + pad + c.Measure(it.Label, 13f) + c.S(8f);
                        c.Text(it.Hotkey.ToString(), lx, cy, 11f, c.T.TextDim);
                    }
                    it.DrawValue(c, right, cy, sel);
                }
                top += ih;
            }

            c.TextCenter("Arrows navigate     Ins hide     End quit",
                r.X + r.Width / 2f, r.Bottom - c.S(FooterH / 2f), 10.5f, c.T.TextDim);
        }
    }
}
