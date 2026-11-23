using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace GlassOverlay
{
    // Thin drawing helper around GDI+ so feature code stays short.
    // Coordinates are screen pixels; wrap design values in S() to respect the UI scale.
    internal sealed class Canvas
    {
        static readonly Dictionary<string, Font> Fonts = new Dictionary<string, Font>();
        static readonly StringFormat Typo = CreateTypo();

        public readonly Graphics G;
        public readonly float Width;
        public readonly float Height;

        public Canvas(Graphics g, float width, float height)
        {
            G = g;
            Width = width;
            Height = height;
            Setup(g);
        }

        public Theme T { get { return Theme.Current; } }
        public float CenterX { get { return Width / 2f; } }
        public float CenterY { get { return Height / 2f; } }

        public float S(float v)
        {
            return v * Theme.Scale;
        }

        public static void Setup(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.CompositingQuality = CompositingQuality.HighSpeed;
            g.InterpolationMode = InterpolationMode.Bilinear;
            // ClearType needs an opaque background; grayscale AA is correct on a transparent surface.
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
        }

        // ---------- shapes ----------

        public void Fill(RectangleF r, Color c, float radius = 0f)
        {
            using (var b = new SolidBrush(c))
            {
                if (radius <= 0f) G.FillRectangle(b, r);
                else using (var p = RoundPath(r, radius)) G.FillPath(b, p);
            }
        }

        public void Stroke(RectangleF r, Color c, float radius = 0f, float width = 1f)
        {
            using (var pen = new Pen(c, width))
            {
                if (radius <= 0f) G.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
                else using (var p = RoundPath(r, radius)) G.DrawPath(pen, p);
            }
        }

        public void Circle(float cx, float cy, float radius, Color c)
        {
            using (var b = new SolidBrush(c)) G.FillEllipse(b, cx - radius, cy - radius, radius * 2, radius * 2);
        }

        public void Ring(float cx, float cy, float radius, Color c, float width)
        {
            using (var pen = new Pen(c, width)) G.DrawEllipse(pen, cx - radius, cy - radius, radius * 2, radius * 2);
        }

        public void Line(float x1, float y1, float x2, float y2, Color c, float width)
        {
            using (var pen = new Pen(c, width))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                G.DrawLine(pen, x1, y1, x2, y2);
            }
        }

        // Themed card: flat background with a hairline border and a barely visible shadow.
        public void Surface(RectangleF r, float radius)
        {
            for (int i = 2; i >= 1; i--)
            {
                float grow = S(1.5f) * i;
                var sr = new RectangleF(r.X - grow, r.Y - grow + S(1.5f), r.Width + grow * 2, r.Height + grow * 2);
                Fill(sr, Color.FromArgb(10, 0, 0, 0), radius + grow);
            }
            Fill(r, T.Surface, radius);
            Stroke(r, T.Hairline, radius);
        }

        // Small chevron made of two strokes. angle: 0 points right, 90 down, 180 left.
        public void Chevron(float cx, float cy, float angle, Color c, float size = 4f)
        {
            float a = angle * (float)Math.PI / 180f;
            float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
            float w = S(size) * 0.55f, h = S(size);
            Func<float, float, PointF> P = (px, py) => new PointF(cx + px * cos - py * sin, cy + px * sin + py * cos);
            using (var pen = new Pen(c, S(1.4f)))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                G.DrawLines(pen, new[] { P(-w, -h), P(w, 0), P(-w, h) });
            }
        }

        // ---------- text ----------

        // Draws text vertically centered on cy. size is in unscaled pixels.
        public void Text(string s, float x, float cy, float size, Color c, bool bold = false)
        {
            var f = GetFont(size, bold);
            using (var b = new SolidBrush(c)) G.DrawString(s, f, b, x, cy - f.Size * 0.72f, Typo);
        }

        public void TextRight(string s, float right, float cy, float size, Color c, bool bold = false)
        {
            Text(s, right - Measure(s, size, bold), cy, size, c, bold);
        }

        public void TextCenter(string s, float cx, float cy, float size, Color c, bool bold = false)
        {
            Text(s, cx - Measure(s, size, bold) / 2f, cy, size, c, bold);
        }

        public float Measure(string s, float size, bool bold = false)
        {
            return G.MeasureString(s, GetFont(size, bold), PointF.Empty, Typo).Width;
        }

        // ---------- layers ----------

        // Draws `body` into an offscreen bitmap covering `bounds`, then blends it with `opacity`.
        public void Layer(RectangleF bounds, float opacity, Action<Canvas> body)
        {
            if (opacity >= 0.995f) { body(this); return; }
            if (opacity <= 0.003f) return;

            int x = (int)Math.Floor(bounds.X), y = (int)Math.Floor(bounds.Y);
            int w = (int)Math.Ceiling(bounds.Width) + 1, h = (int)Math.Ceiling(bounds.Height) + 1;
            using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
            {
                using (var lg = Graphics.FromImage(bmp))
                {
                    lg.TranslateTransform(-x, -y);
                    body(new Canvas(lg, Width, Height));
                }
                var cm = new ColorMatrix();
                cm.Matrix33 = opacity;
                using (var ia = new ImageAttributes())
                {
                    ia.SetColorMatrix(cm);
                    G.DrawImage(bmp, new Rectangle(x, y, w, h), 0, 0, w, h, GraphicsUnit.Pixel, ia);
                }
            }
        }

        // ---------- internals ----------

        static Font GetFont(float size, bool bold)
        {
            float px = (float)Math.Round(size * Theme.Scale * 4f) / 4f;
            string key = (bold ? "b" : "r") + px;
            Font f;
            if (!Fonts.TryGetValue(key, out f))
            {
                f = new Font(bold ? Theme.FontBold : Theme.Font, px, FontStyle.Regular, GraphicsUnit.Pixel);
                Fonts[key] = f;
            }
            return f;
        }

        static StringFormat CreateTypo()
        {
            var sf = (StringFormat)StringFormat.GenericTypographic.Clone();
            sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
            return sf;
        }

        static GraphicsPath RoundPath(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            radius = Math.Min(radius, Math.Min(r.Width, r.Height) / 2f);
            float d = radius * 2f;
            if (d < 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    internal static class Anim
    {
        // Frame-rate independent smoothing toward a target; snaps when close so the loop can go idle.
        public static float To(float current, float target, float dt, float speed = 18f)
        {
            float v = current + (target - current) * (1f - (float)Math.Exp(-speed * dt));
            return Math.Abs(target - v) < 0.001f ? target : v;
        }

        public static float OutCubic(float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            float u = 1f - t;
            return 1f - u * u * u;
        }

        public static Color Mix(Color a, Color b, float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static Color Alpha(Color c, float a)
        {
            a = a < 0f ? 0f : (a > 1f ? 1f : a);
            return Color.FromArgb((int)(c.A * a), c.R, c.G, c.B);
        }
    }
}
