using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GlassOverlay
{
    // ======================================================================
    // Menu entries. Each entry keeps its own value: read it from Features.
    //   Toggle  -> .On          Slider -> .Value
    //   Choice  -> .Index/.Text Button -> runs an action when pressed
    //   Section -> collapsible group header
    // Every entry has an optional `Changed` callback.
    // ======================================================================

    internal abstract class MenuItem
    {
        public string Label;
        public Keys Hotkey = Keys.None;   // works even when the menu is hidden
        public Action Changed;            // called after the value changes
        internal Menu Owner;

        public virtual float Height { get { return Theme.RowHeight; } }
        public virtual bool DrawsOwnHighlight { get { return false; } }

        public abstract void Change(int dir);          // Left / Right arrows
        public virtual void Press() { Change(1); }     // Enter or hotkey
        public virtual void Click(float x, MouseButtons button) { if (button == MouseButtons.Right) Change(-1); else Press(); }
        public virtual void Drag(float x) { }          // mouse moved while the button is held
        public virtual bool UsesWheel { get { return true; } }
        public abstract void Reset();
        public virtual bool Animate(float dt) { return false; } // true while still moving

        // Saving to overlay.ini. Return null for entries that have nothing to save.
        public virtual string Save() { return null; }
        public virtual void Load(string value) { }

        // Short state text for notifications ("On", "12", "Circle"). null = do not report.
        public virtual string Describe() { return null; }

        // Draws the whole row. r is the row rectangle, inner content starts at r.X + padding.
        public virtual void Draw(Canvas c, RectangleF r, float pad, bool selected)
        {
            float cy = r.Y + r.Height / 2f;
            c.Text(Label, r.X + pad, cy, Theme.FontSize, c.T.Text);
            if (Hotkey != Keys.None)
                c.Text(Hotkey.ToString(), r.X + pad + c.Measure(Label, Theme.FontSize) + c.S(8f), cy, 11.5f, c.T.TextDim);
            DrawValue(c, r.Right - pad, cy, selected);
        }

        protected virtual void DrawValue(Canvas c, float right, float cy, bool selected) { }

        protected void Notify()
        {
            if (Changed != null) Changed();
            if (Owner != null) Owner.RaiseItemChanged(this);
        }
    }

    internal sealed class Section : MenuItem
    {
        public bool Collapsed;
        float turn; // 0 expanded .. 1 collapsed

        public override float Height { get { return Theme.SectionHeight; } }
        public override bool UsesWheel { get { return false; } }
        public override void Change(int dir) { Collapsed = !Collapsed; Notify(); }
        public override void Reset() { }
        public override string Save() { return Collapsed ? "collapsed" : "open"; }
        public override void Load(string v) { Collapsed = v == "collapsed"; turn = Collapsed ? 1f : 0f; }

        public override bool Animate(float dt)
        {
            turn = Anim.To(turn, Collapsed ? 1f : 0f, dt, 20f);
            return turn != (Collapsed ? 1f : 0f);
        }

        public override void Draw(Canvas c, RectangleF r, float pad, bool selected)
        {
            float cy = r.Y + r.Height / 2f;
            Color col = selected ? c.T.Text : c.T.TextDim;
            c.Chevron(r.X + pad + c.S(4f), cy, 90f - 90f * turn, col, 3.5f);
            c.Text(Label, r.X + pad + c.S(16f), cy, 12.5f, col);
        }
    }

    internal sealed class Toggle : MenuItem
    {
        public bool On;
        public bool Default;
        float knob;

        public Toggle(bool on) { On = Default = on; knob = on ? 1f : 0f; }

        public override void Change(int dir) { On = !On; Notify(); }
        public override void Reset() { if (On != Default) { On = Default; Notify(); } }
        public override string Save() { return On ? "on" : "off"; }
        public override string Describe() { return On ? "On" : "Off"; }
        public override void Load(string v) { On = v == "on"; knob = On ? 1f : 0f; Notify(); }

        public override bool Animate(float dt)
        {
            knob = Anim.To(knob, On ? 1f : 0f, dt, 20f);
            return knob != (On ? 1f : 0f);
        }

        protected override void DrawValue(Canvas c, float right, float cy, bool selected)
        {
            float w = c.S(28f), h = c.S(16f);
            var track = new RectangleF(right - w, cy - h / 2f, w, h);
            c.Fill(track, Anim.Mix(c.T.Track, c.T.On, knob), h / 2f);
            float d = h - c.S(4f);
            float kx = track.X + c.S(2f) + (w - c.S(4f) - d) * knob + d / 2f;
            c.Circle(kx, cy, d / 2f, Anim.Mix(c.T.KnobOff, c.T.KnobOn, knob));
        }
    }

    internal sealed class Slider : MenuItem
    {
        public float Value, Min, Max, Step, Default;
        public string Format = "0";   // "0.0" for one decimal, etc.
        float shown;
        RectangleF track;             // last drawn track, for mouse input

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
        public override void Click(float x, MouseButtons button) { Drag(x); }

        public override void Drag(float x)
        {
            if (track.Width <= 0f) return;
            float t = (x - track.X) / track.Width;
            float v = Clamp(Min + t * (Max - Min));
            if (v != Value) { Value = v; Notify(); }
        }

        public override void Reset() { if (Value != Default) { Value = Default; Notify(); } }
        public override string Save() { return Value.ToString(CultureInfo.InvariantCulture); }
        public override string Describe() { return Value.ToString(Format); }

        public override void Load(string v)
        {
            float f;
            if (!float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f)) return;
            Value = shown = Clamp(f);
            Notify();
        }

        public override bool Animate(float dt)
        {
            shown = Anim.To(shown, Value, dt, 22f);
            return shown != Value;
        }

        protected override void DrawValue(Canvas c, float right, float cy, bool selected)
        {
            float valueW = c.S(26f);
            c.TextRight(Value.ToString(Format), right, cy, 12f, selected ? c.T.Text : c.T.TextDim);

            float w = c.S(84f), h = c.S(3f);
            track = new RectangleF(right - valueW - w, cy - h / 2f, w, h);
            float t = Max > Min ? (shown - Min) / (Max - Min) : 0f;
            c.Fill(track, c.T.Track, h / 2f);
            if (t > 0f) c.Fill(new RectangleF(track.X, track.Y, w * t, h), c.T.On, h / 2f);
            c.Circle(track.X + w * t, cy, c.S(5f), c.T.On);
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
        public override string Save() { return Text; }
        public override string Describe() { return Text; }

        public override void Load(string v)
        {
            int i = Array.IndexOf(Options, v);
            if (i < 0) return;
            Index = i;
            Notify();
        }

        protected override void DrawValue(Canvas c, float right, float cy, bool selected)
        {
            float chev = c.S(12f);
            c.TextRight(Text, right - chev, cy, 12f, selected ? c.T.Text : c.T.TextDim);
            c.Chevron(right - c.S(3f), cy, 0f, c.T.TextDim, 3.5f);
            if (selected)
            {
                float lx = right - chev - c.Measure(Text, 12f) - c.S(9f);
                c.Chevron(lx, cy, 180f, c.T.TextDim, 3.5f);
            }
        }
    }

    // Pill button, like "+ New bot". Filled = primary look, outlined otherwise.
    internal sealed class Button : MenuItem
    {
        public Action OnPress;
        public bool Filled;
        float flash;

        public override bool DrawsOwnHighlight { get { return true; } }
        public override bool UsesWheel { get { return false; } }
        public override string Describe() { return "Done"; }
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
            flash = Anim.To(flash, 0f, dt, 8f);
            return flash > 0f;
        }

        public override void Draw(Canvas c, RectangleF r, float pad, bool selected)
        {
            float h = c.S(24f);
            float w = c.Measure(Label, 12.5f, true) + c.S(24f);
            var pill = new RectangleF(r.X + pad - c.S(2f), r.Y + (r.Height - h) / 2f, w, h);
            bool fill = Filled || selected;
            Color bg = fill ? c.T.On : c.T.Selection;
            if (flash > 0f) bg = Anim.Mix(bg, c.T.Track, flash);
            c.Fill(pill, bg, c.S(7f));
            if (!fill) c.Stroke(pill, c.T.SelectionBorder, c.S(7f));
            c.TextCenter(Label, pill.X + w / 2f, pill.Y + h / 2f, 12.5f, fill ? c.T.OnText : c.T.Text, true);
            if (Hotkey != Keys.None)
                c.Text(Hotkey.ToString(), pill.Right + c.S(8f), pill.Y + h / 2f, 11.5f, c.T.TextDim);
        }
    }

    // ======================================================================
    // The menu itself: building, keyboard navigation and drawing.
    // ======================================================================

    internal sealed class Menu
    {
        public readonly List<MenuItem> Items = new List<MenuItem>();
        public string Title = "Overlay";
        public bool Visible = true;

        public Action CloseRequested;   // the header close button was clicked

        // Fires after any entry changes (not while loading saved settings).
        public event Action<MenuItem> ItemChanged;
        bool importing;

        internal void RaiseItemChanged(MenuItem item)
        {
            if (!importing && ItemChanged != null) ItemChanged(item);
        }

        int selected = -1;
        float selTop;   // animated y offset of the highlight (unscaled)
        float fade;     // 0 hidden .. 1 shown

        // Last drawn layout, used for mouse hit testing (pixels relative to the overlay).
        RectangleF panelRect, closeRect;
        RectangleF[] rows = new RectangleF[0];
        bool hoverClose;
        int dragging = -1;

        // ---------- building ----------

        public Section Section(string title, bool collapsed = false)
        {
            return Add(new Section { Label = title, Collapsed = collapsed });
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

        public Button Button(string label, Action onPress, Keys hotkey = Keys.None, bool filled = false)
        {
            return Add(new Button { Label = label, OnPress = onPress, Hotkey = hotkey, Filled = filled });
        }

        public void ResetAll()
        {
            foreach (var it in Items) it.Reset();
        }

        // Entries are stored as "Section/Label" = value.
        public void Export(IDictionary<string, string> values)
        {
            string section = "";
            foreach (var it in Items)
            {
                if (it is Section) section = it.Label;
                string v = it.Save();
                if (v != null) values[section + "/" + it.Label] = v;
            }
        }

        public void Import(IDictionary<string, string> values)
        {
            importing = true;
            try
            {
                string section = "";
                foreach (var it in Items)
                {
                    if (it is Section) section = it.Label;
                    string v;
                    if (values.TryGetValue(section + "/" + it.Label, out v)) it.Load(v);
                }
            }
            finally
            {
                importing = false;
            }
        }

        T Add<T>(T item) where T : MenuItem
        {
            item.Owner = this;
            Items.Add(item);
            if (selected < 0) selected = Items.Count - 1;
            selTop = TopOf(selected);
            return item;
        }

        // An entry is hidden when the section above it is collapsed.
        bool IsHidden(int index)
        {
            if (Items[index] is Section) return false;
            for (int i = index - 1; i >= 0; i--)
            {
                var s = Items[i] as Section;
                if (s != null) return s.Collapsed;
            }
            return false;
        }

        // ---------- input ----------

        public void Move(int dir)
        {
            if (selected < 0) return;
            int i = selected;
            for (int n = 0; n < Items.Count; n++)
            {
                i = ((i + dir) % Items.Count + Items.Count) % Items.Count;
                if (!IsHidden(i)) { selected = i; return; }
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

        // ---------- mouse ----------

        public bool Contains(PointF p)
        {
            return Visible && panelRect.Contains(p);
        }

        // Returns true when something under the cursor changed and the menu must redraw.
        public bool MouseMove(PointF p)
        {
            bool before = hoverClose;
            int prev = selected;
            hoverClose = closeRect.Contains(p);
            if (dragging >= 0) { Items[dragging].Drag(p.X); return true; }
            int i = RowAt(p);
            if (i >= 0) selected = i;
            return before != hoverClose || prev != selected;
        }

        public void MouseDown(PointF p, MouseButtons button)
        {
            if (!Visible) return;
            if (closeRect.Contains(p))
            {
                if (CloseRequested != null) CloseRequested();
                return;
            }
            int i = RowAt(p);
            if (i < 0) return;
            selected = i;
            Items[i].Click(p.X, button);
            if (button == MouseButtons.Left) dragging = i;
        }

        public void MouseUp()
        {
            dragging = -1;
        }

        public void MouseLeave()
        {
            hoverClose = false;
        }

        public void Wheel(PointF p, int delta)
        {
            int i = RowAt(p);
            if (i < 0 || !Items[i].UsesWheel) return;
            selected = i;
            Items[i].Change(delta > 0 ? 1 : -1);
        }

        int RowAt(PointF p)
        {
            if (!Visible) return -1;
            for (int i = 0; i < rows.Length && i < Items.Count; i++)
                if (!IsHidden(i) && rows[i].Contains(p)) return i;
            return -1;
        }

        // ---------- animation ----------

        // Returns true while anything is still moving.
        public bool Update(float dt)
        {
            bool moving = false;
            fade = Anim.To(fade, Visible ? 1f : 0f, dt, 18f);
            moving |= fade != (Visible ? 1f : 0f);
            if (selected >= 0)
            {
                float target = TopOf(selected);
                selTop = Anim.To(selTop, target, dt, 24f);
                moving |= selTop != target;
            }
            foreach (var it in Items) moving |= it.Animate(dt);
            return moving;
        }

        // ---------- drawing ----------

        float TopOf(int index)
        {
            float y = Theme.HeaderHeight + 4f;
            for (int i = 0; i < index; i++)
                if (!IsHidden(i)) y += Items[i].Height;
            return y;
        }

        public void Draw(Canvas c)
        {
            if (fade <= 0f) return;
            float w = c.S(Theme.MenuWidth);
            float h = c.S(TopOf(Items.Count) + 8f);
            float x = c.S(Theme.MenuX);
            float y = c.S(Theme.MenuY) - (1f - fade) * c.S(6f);
            var panel = new RectangleF(x, y, w, h);
            var bounds = new RectangleF(x - c.S(8f), y - c.S(8f), w + c.S(16f), h + c.S(18f));
            c.Layer(bounds, fade, lc => DrawPanel(lc, panel));
        }

        void DrawPanel(Canvas c, RectangleF r)
        {
            float pad = c.S(Theme.Padding);
            c.Surface(r, c.S(Theme.Radius));

            panelRect = r;
            if (rows.Length != Items.Count) rows = new RectangleF[Items.Count];

            // Header: title left, close button right, divider below.
            float hy = r.Y + c.S(Theme.HeaderHeight) / 2f;
            c.Text(Title, r.X + pad, hy, 13.5f, c.T.Text, true);
            float cs = c.S(24f);
            closeRect = new RectangleF(r.Right - c.S(9f) - cs, hy - cs / 2f, cs, cs);
            if (hoverClose) c.Fill(closeRect, c.T.Selection, c.S(6f));
            float xr = c.S(4f), ccx = closeRect.X + cs / 2f;
            Color xc = hoverClose ? c.T.Text : c.T.TextDim;
            c.Line(ccx - xr, hy - xr, ccx + xr, hy + xr, xc, c.S(1.4f));
            c.Line(ccx - xr, hy + xr, ccx + xr, hy - xr, xc, c.S(1.4f));
            float dy = r.Y + c.S(Theme.HeaderHeight);
            c.Line(r.X, dy, r.Right, dy, c.T.Hairline, 1f);

            float inset = c.S(6f);
            if (selected >= 0 && !Items[selected].DrawsOwnHighlight)
            {
                var hl = new RectangleF(r.X + inset, r.Y + c.S(selTop + 1f), r.Width - inset * 2, c.S(Items[selected].Height - 2f));
                c.Fill(hl, c.T.Selection, c.S(7f));
                c.Stroke(hl, c.T.SelectionBorder, c.S(7f));
            }

            float top = r.Y + c.S(Theme.HeaderHeight + 4f);
            for (int i = 0; i < Items.Count; i++)
            {
                if (IsHidden(i)) { rows[i] = RectangleF.Empty; continue; }
                var it = Items[i];
                float ih = c.S(it.Height);
                rows[i] = new RectangleF(r.X + inset, top, r.Width - inset * 2, ih);
                it.Draw(c, rows[i], pad - inset, i == selected);
                top += ih;
            }
        }
    }
}
