using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace GlassOverlay
{
    // Click-through, topmost, per-pixel-alpha window that follows the target window's client area.
    // It only redraws when something changes, so it costs nothing while idle.
    // Target window, keys and the settings file are configured in Config.cs.
    internal sealed class OverlayWindow : Form
    {
        readonly Menu menu = new Menu();
        readonly Widgets widgets = new Widgets();
        readonly Features features;
        readonly string targetTitle;
        readonly Timer timer = new Timer();
        readonly Stopwatch clock = new Stopwatch();
        readonly Dictionary<Keys, double> held = new Dictionary<Keys, double>();

        IntPtr target;
        bool targetFound, wasActive, interactive;
        Rectangle area;
        double last, nextTargetCheck, saveAt;
        int lastSecond = -1;
        bool dirty = true;

        IntPtr memDc, dib, oldBmp;
        Bitmap surface;

        public OverlayWindow(string targetTitle)
        {
            this.targetTitle = targetTitle ?? Config.TargetTitle;
            features = new Features(menu, widgets);
            menu.CloseRequested = Close;
            LoadSettings();

            int screenH = Screen.PrimaryScreen.Bounds.Height;
            Theme.Scale = screenH >= 2000 ? 1.5f : (screenH >= 1400 ? 1.25f : 1f);

            Text = "Overlay";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;

            timer.Interval = 15;
            timer.Tick += (s, e) => Tick();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_TOOLWINDOW
                            | Native.WS_EX_TOPMOST | Native.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            clock.Start();
            UpdateTarget();
            timer.Start();
        }

        void Tick()
        {
            double now = clock.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(0.1, now - last);
            last = now;

            if (now >= nextTargetCheck)
            {
                UpdateTarget();
                nextTargetCheck = now + 0.25;
            }

            bool active = IsActive();
            if (active != wasActive)
            {
                wasActive = active;
                held.Clear();
                dirty = true;
            }
            if (active) PollKeys(now);

            SetInteractive(active && menu.Visible);
            bool moving = menu.Update(dt);
            bool changed = features.Update(dt);
            changed |= widgets.Update(dt);

            if (saveAt > 0 && now >= saveAt)
            {
                SaveSettings();
                saveAt = 0;
            }

            int sec = DateTime.Now.Second;
            if (dirty || moving || changed || sec != lastSecond)
            {
                Render();
                lastSecond = sec;
                dirty = false;
            }
        }

        // ---------- target tracking ----------

        void UpdateTarget()
        {
            Rectangle r = Screen.PrimaryScreen.Bounds;
            targetFound = false;
            if (HasTarget)
            {
                if (!Native.IsWindow(target)) target = FindTarget();
                Native.RECT cr;
                if (target != IntPtr.Zero && !Native.IsIconic(target) && Native.GetClientRect(target, out cr) && cr.Right > 0 && cr.Bottom > 0)
                {
                    var origin = new Native.POINT(0, 0);
                    Native.ClientToScreen(target, ref origin);
                    r = new Rectangle(origin.X, origin.Y, cr.Right, cr.Bottom);
                    targetFound = true;
                }
            }

            if (r != area)
            {
                area = r;
                Bounds = r;
                CreateSurface(r.Width, r.Height);
                dirty = true;
            }
        }

        bool HasTarget
        {
            get { return targetTitle != null || Config.TargetProcess != null; }
        }

        IntPtr FindTarget()
        {
            if (targetTitle != null) return Native.FindWindow(null, targetTitle);
            string name = Path.GetFileNameWithoutExtension(Config.TargetProcess);
            IntPtr found = IntPtr.Zero;
            foreach (var p in Process.GetProcessesByName(name))
            {
                if (found == IntPtr.Zero && p.MainWindowHandle != IntPtr.Zero) found = p.MainWindowHandle;
                p.Dispose();
            }
            return found;
        }

        // Without a target the overlay is always on. With one, it shows only while the game is
        // running (and, if Config.OnlyWhenTargetFocused, only while the game is in front).
        bool IsActive()
        {
            if (!HasTarget) return true;
            if (!targetFound) return false;
            return !Config.OnlyWhenTargetFocused || Native.GetForegroundWindow() == target;
        }

        // ---------- mouse ----------

        // While the menu is open the window accepts clicks on drawn pixels (fully transparent
        // pixels still pass through). Otherwise every click goes straight to the game.
        void SetInteractive(bool on)
        {
            if (on == interactive) return;
            interactive = on;
            int style = Native.GetWindowLong(Handle, Native.GWL_EXSTYLE);
            style = on ? style & ~Native.WS_EX_TRANSPARENT : style | Native.WS_EX_TRANSPARENT;
            Native.SetWindowLong(Handle, Native.GWL_EXSTYLE, style);
            if (!on) { menu.MouseUp(); widgets.MouseUp(); }
        }

        void MouseChanged()
        {
            dirty = true;
            saveAt = clock.Elapsed.TotalSeconds + 0.5;
        }

        protected override void WndProc(ref Message m)
        {
            // Clicking the overlay must never take focus away from the game.
            if (m.Msg == Native.WM_MOUSEACTIVATE)
            {
                m.Result = (IntPtr)Native.MA_NOACTIVATE;
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (widgets.IsDragging)
            {
                widgets.MouseMove(e.Location);
                dirty = true;
                return;
            }
            if (menu.MouseMove(e.Location)) dirty = true;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (menu.Contains(e.Location)) menu.MouseDown(e.Location, e.Button);
            else if (e.Button == MouseButtons.Left) widgets.MouseDown(e.Location);
            MouseChanged();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            menu.MouseUp();
            widgets.MouseUp();
            MouseChanged();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            menu.Wheel(e.Location, e.Delta);
            MouseChanged();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            menu.MouseLeave();
            dirty = true;
        }

        // ---------- settings ----------

        string SettingsPath
        {
            get { return Config.SettingsFile == null ? null : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Config.SettingsFile); }
        }

        void LoadSettings()
        {
            if (SettingsPath == null) return;
            try
            {
                var values = SettingsFile.Read(SettingsPath);
                menu.Import(values);
                widgets.Import(values);
            }
            catch (IOException) { } // unreadable file: start with defaults
        }

        void SaveSettings()
        {
            if (SettingsPath == null) return;
            try
            {
                var values = new Dictionary<string, string>();
                menu.Export(values);
                widgets.Export(values);
                SettingsFile.Write(SettingsPath, values);
            }
            catch (IOException) { }               // folder not writable: keep running without saving
            catch (UnauthorizedAccessException) { }
        }

        // ---------- input ----------

        void PollKeys(double now)
        {
            Key(Config.MenuKey, now, false, () => menu.Visible = !menu.Visible);
            Key(Config.QuitKey, now, false, Close);

            if (menu.Visible)
            {
                Key(Keys.Up, now, true, () => menu.Move(-1));
                Key(Keys.Down, now, true, () => menu.Move(1));
                Key(Keys.Left, now, true, () => menu.ChangeSelected(-1));
                Key(Keys.Right, now, true, () => menu.ChangeSelected(1));
                Key(Keys.Enter, now, false, menu.PressSelected);
            }

            foreach (var it in menu.Items)
            {
                var item = it;
                if (item.Hotkey != Keys.None) Key(item.Hotkey, now, false, item.Press);
            }
        }

        // Fires on press; repeatable keys auto-repeat while held.
        void Key(Keys key, double now, bool repeat, Action action)
        {
            bool down = (Native.GetAsyncKeyState((int)key) & 0x8000) != 0;
            double next;
            bool wasDown = held.TryGetValue(key, out next);

            if (!down)
            {
                if (wasDown) held.Remove(key);
                return;
            }
            if (!wasDown)
            {
                held[key] = now + 0.35;
                action();
                dirty = true;
                saveAt = now + 0.5;
            }
            else if (repeat && now >= next)
            {
                held[key] = now + 0.07;
                action();
                dirty = true;
                saveAt = now + 0.5;
            }
        }

        // ---------- rendering ----------

        void CreateSurface(int w, int h)
        {
            FreeSurface();
            var bi = new Native.BITMAPINFOHEADER();
            bi.biSize = 40;
            bi.biWidth = w;
            bi.biHeight = -h; // top-down rows
            bi.biPlanes = 1;
            bi.biBitCount = 32;

            IntPtr bits;
            memDc = Native.CreateCompatibleDC(IntPtr.Zero);
            dib = Native.CreateDIBSection(memDc, ref bi, 0, out bits, IntPtr.Zero, 0);
            oldBmp = Native.SelectObject(memDc, dib);
            // GDI+ draws straight into the DIB memory: no per-frame copies.
            surface = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits);
        }

        void FreeSurface()
        {
            if (surface != null) { surface.Dispose(); surface = null; }
            if (memDc != IntPtr.Zero)
            {
                Native.SelectObject(memDc, oldBmp);
                Native.DeleteObject(dib);
                Native.DeleteDC(memDc);
                memDc = IntPtr.Zero;
            }
        }

        void Render()
        {
            if (surface == null) return;
            using (var g = Graphics.FromImage(surface))
            {
                g.Clear(Color.Transparent);
                if (wasActive) // inactive: present an empty frame
                {
                    var c = new Canvas(g, area.Width, area.Height);
                    features.Draw(c);
                    widgets.Draw(c);
                    menu.Draw(c);
                }
            }

            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            try
            {
                var dst = new Native.POINT(area.X, area.Y);
                var size = new Native.SIZE(area.Width, area.Height);
                var src = new Native.POINT(0, 0);
                var blend = new Native.BLENDFUNCTION();
                blend.BlendOp = Native.AC_SRC_OVER;
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = Native.AC_SRC_ALPHA;
                Native.UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, Native.ULW_ALPHA);
            }
            finally
            {
                Native.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Stop();
            timer.Dispose();
            SaveSettings();
            FreeSurface();
            base.OnFormClosed(e);
        }
    }

    // Renders one frame over a synthetic backdrop to a PNG, for screenshots and quick visual checks.
    internal static class Preview
    {
        public static void Render(string path, bool light)
        {
            const int w = 1600, h = 900;
            var menu = new Menu();
            var widgets = new Widgets();
            var features = new Features(menu, widgets);
            if (light)
                foreach (var it in menu.Items)
                    if (it.Label == "Theme") it.Change(1);
            menu.Move(2);
            foreach (var widget in widgets.All)
            {
                var n = widget as Notifications;
                if (n != null) n.Show("Crosshair", "Style: Dot");
            }
            for (int i = 0; i < 60; i++) { menu.Update(1f / 60f); widgets.Update(1f / 60f); }

            using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                Canvas.Setup(g);
                using (var bg = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, w, h + 1),
                    Color.FromArgb(255, 92, 120, 150), Color.FromArgb(255, 40, 52, 66), 90f))
                    g.FillRectangle(bg, 0, 0, w, h);
                var c = new Canvas(g, w, h);
                c.Fill(new RectangleF(0, h * 0.62f, w, h * 0.38f), Color.FromArgb(70, 20, 26, 30));
                features.Draw(c);
                widgets.Draw(c);
                menu.Draw(c);
                bmp.Save(path, ImageFormat.Png);
            }
        }
    }
}
