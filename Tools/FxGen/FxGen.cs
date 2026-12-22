using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Paints flipbook frames for battle effects (256x256 cells, cartoon style with dark outlines
// to match the unit sprites). Each effect goes to Assets/_Game/Art/Fx/<Name>/Fx_<Name>_NN.png.
public static class FxGen
{
    const int S = 256;
    const double C = S / 2.0;

    static Color Rgb(double r, double g, double b, double a)
    {
        return Color.FromArgb((byte)(Clamp(a) * 255), (byte)(Clamp(r) * 255), (byte)(Clamp(g) * 255), (byte)(Clamp(b) * 255));
    }
    static Color Rgb(double r, double g, double b) { return Rgb(r, g, b, 1); }
    static double Clamp(double x) { return x < 0 ? 0 : (x > 1 ? 1 : x); }
    static double EaseOut(double t) { return 1 - (1 - t) * (1 - t) * (1 - t); }
    static Brush Solid(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
    static Pen Stroke(Color c, double w) { var p = new Pen(Solid(c), w); p.LineJoin = PenLineJoin.Round; p.StartLineCap = PenLineCap.Round; p.EndLineCap = PenLineCap.Round; p.Freeze(); return p; }
    static Geometry Poly(params Point[] pts)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(pts[0], true, true);
            for (int i = 1; i < pts.Length; i++) c.LineTo(pts[i], true, true);
        }
        g.Freeze(); return g;
    }
    static Point Polar(double r, double deg) { double a = deg * Math.PI / 180; return new Point(C + r * Math.Cos(a), C + r * Math.Sin(a)); }

    static void Save(DrawingVisual dv, string path)
    {
        var rtb = new RenderTargetBitmap(S, S, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using (var fs = File.Create(path)) enc.Save(fs);
    }

    // ---------- Hit: a white-hot star that pops, an impact ring, shards flying out ----------
    static void HitFrame(DrawingContext dc, int i, int n)
    {
        double t = (double)i / (n - 1);
        Color outline = Rgb(0.30, 0.09, 0.03);

        // impact ring
        double ringR = 26 + 92 * EaseOut(t);
        double ringW = 14 * (1 - t) + 1;
        dc.DrawEllipse(null, Stroke(Rgb(1, 0.92, 0.6, 0.95 * (1 - t)), ringW), new Point(C, C), ringR, ringR);

        // star burst: pops big, then shrinks and fades (no dark blob at the end)
        double[] growKeys = { 0.75, 1.0, 0.8, 0.5, 0.22, 0 };
        double[] alphaKeys = { 1, 1, 1, 0.8, 0.5, 0 };
        double grow = growKeys[Math.Min(i, growKeys.Length - 1)];
        double sa = alphaKeys[Math.Min(i, alphaKeys.Length - 1)];
        if (grow > 0.02)
        {
            int spikes = 8;
            double outer = 100 * grow, inner = 32 * grow;
            var pts = new Point[spikes * 2];
            for (int k = 0; k < spikes * 2; k++)
            {
                double r = (k % 2 == 0) ? outer * (k % 4 == 0 ? 1.0 : 0.62) : inner;
                pts[k] = Polar(r, k * 180.0 / spikes - 90 + 8);
            }
            var fill = new RadialGradientBrush();
            fill.GradientStops.Add(new GradientStop(Rgb(1, 1, 1, sa), 0));
            fill.GradientStops.Add(new GradientStop(Rgb(1, 0.95, 0.55, sa), 0.35));
            fill.GradientStops.Add(new GradientStop(Rgb(1, 0.62, 0.12, sa), 1));
            fill.Freeze();
            dc.DrawGeometry(fill, Stroke(Rgb(0.30, 0.09, 0.03, sa), 6 * grow + 1), Poly(pts));
            dc.DrawEllipse(Solid(Rgb(1, 1, 1, sa)), null, new Point(C, C), inner * 0.75, inner * 0.75);
        }

        // shards flying out from frame 1
        if (i >= 1)
        {
            double[] ang = { -70, -15, 35, 100, 160, 215, 260 };
            double fade = 1 - Math.Pow(t, 2);
            for (int k = 0; k < ang.Length; k++)
            {
                double d = 46 + 70 * EaseOut((t - 0.15) / 0.85);
                double len = 34 * (1 - t) + 10;
                double a = ang[k] + k * 3;
                Point p0 = Polar(d, a), p1 = Polar(d + len, a);
                Point side = Polar(7 * (1 - t) + 3, a + 90); side.X -= C; side.Y -= C;
                var shard = Poly(new Point(p0.X + side.X, p0.Y + side.Y), p1, new Point(p0.X - side.X, p0.Y - side.Y));
                dc.DrawGeometry(Solid(Rgb(1, 0.9, 0.45, fade)), Stroke(Rgb(0.30, 0.09, 0.03, fade), 3), shard);
            }
        }
    }

    // ---------- Death: a cartoon smoke poof with a few sparkles ----------
    static readonly double[,] Puffs =
    {
        // x, y (from centre), max radius, delay
        { 0, 4, 58, 0.00 }, { -46, 18, 40, 0.05 }, { 46, 16, 42, 0.03 }, { -24, -34, 40, 0.08 },
        { 28, -32, 38, 0.06 }, { -58, -12, 30, 0.12 }, { 60, -10, 28, 0.10 }, { 0, -56, 30, 0.14 }, { 0, 46, 32, 0.09 },
    };

    static void Sparkle(DrawingContext dc, Point p, double r, double alpha)
    {
        if (r < 1) return;
        var star = Poly(new Point(p.X, p.Y - r), new Point(p.X + r * 0.28, p.Y - r * 0.28), new Point(p.X + r, p.Y), new Point(p.X + r * 0.28, p.Y + r * 0.28),
                        new Point(p.X, p.Y + r), new Point(p.X - r * 0.28, p.Y + r * 0.28), new Point(p.X - r, p.Y), new Point(p.X - r * 0.28, p.Y - r * 0.28));
        dc.DrawGeometry(Solid(Rgb(1, 0.97, 0.75, alpha)), Stroke(Rgb(0.3, 0.2, 0.1, alpha), 3), star);
    }

    static void DeathFrame(DrawingContext dc, int i, int n)
    {
        double t = (i + 0.6) / n;   // frame 1 already shows the puff
        int count = Puffs.GetLength(0);
        var pos = new Point[count];
        var rad = new double[count];
        for (int k = 0; k < count; k++)
        {
            double lt = Clamp((t - Puffs[k, 3]) / (1 - Puffs[k, 3]));
            // pop up fast, hold, then shrink away while drifting outward and up
            double size = lt < 0.25 ? EaseOut(lt / 0.25) : 1 - Math.Pow((lt - 0.25) / 0.75, 1.6);
            double drift = 1 + 0.45 * lt;
            pos[k] = new Point(C + Puffs[k, 0] * drift, C + Puffs[k, 1] * drift - 22 * lt);
            rad[k] = Puffs[k, 2] * Math.Max(0, size) * 0.95;
        }
        double alpha = t < 0.7 ? 1 : 1 - (t - 0.7) / 0.3;
        // outline pass first (thicker circles), then fills on top: one outline around the whole cloud
        Brush outline = Solid(Rgb(0.22, 0.17, 0.28, alpha));
        for (int k = 0; k < count; k++) if (rad[k] > 1) dc.DrawEllipse(outline, null, pos[k], rad[k] + 5, rad[k] + 5);
        Brush shade = Solid(Rgb(0.72, 0.68, 0.80, alpha));
        Brush body = Solid(Rgb(0.93, 0.91, 0.97, alpha));
        for (int k = 0; k < count; k++) if (rad[k] > 1) dc.DrawEllipse(shade, null, pos[k], rad[k], rad[k]);
        for (int k = 0; k < count; k++) if (rad[k] > 1) dc.DrawEllipse(body, null, new Point(pos[k].X - rad[k] * 0.12, pos[k].Y - rad[k] * 0.16), rad[k] * 0.82, rad[k] * 0.80);
        Brush shine = Solid(Rgb(1, 1, 1, alpha * 0.9));
        for (int k = 0; k < count; k++) if (rad[k] > 6) dc.DrawEllipse(shine, null, new Point(pos[k].X - rad[k] * 0.35, pos[k].Y - rad[k] * 0.38), rad[k] * 0.22, rad[k] * 0.16);

        // sparkles burst out between frames 1 and 6
        double[,] sp = { { -80, -60, 1.0 }, { 84, -48, 0.8 }, { -70, 70, 0.7 }, { 78, 64, 0.9 }, { 0, -100, 0.75 } };
        double st = Clamp((t - 0.1) / 0.6);
        if (st > 0 && st < 1)
            for (int k = 0; k < sp.GetLength(0); k++)
            {
                double f = EaseOut(st);
                Sparkle(dc, new Point(C + sp[k, 0] * (0.5 + 0.6 * f), C + sp[k, 1] * (0.5 + 0.6 * f)), 16 * sp[k, 2] * Math.Sin(Math.PI * st), 1);
            }
    }

    static void Write(string root, string name, int n, Action<DrawingContext, int, int> frame)
    {
        for (int i = 0; i < n; i++)
        {
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen()) frame(dc, i, n);
            Save(dv, Path.Combine(root, name, string.Format("Fx_{0}_{1:00}.png", name, i + 1)));
        }
    }

    public static void Run(string fxRoot)
    {
        Write(fxRoot, "Hit", 6, HitFrame);
        Write(fxRoot, "Death", 9, DeathFrame);
    }

    // all frames of one effect side by side, for a quick look
    public static void Sheet(string fxRoot, string name, string outPath)
    {
        var files = Directory.GetFiles(Path.Combine(fxRoot, name), "*.png");
        Array.Sort(files);
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(Solid(Rgb(0.33, 0.30, 0.38)), null, new Rect(0, 0, S * files.Length, S));
            for (int i = 0; i < files.Length; i++)
            {
                var b = new BitmapImage();
                b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(files[i]); b.EndInit();
                dc.DrawImage(b, new Rect(i * S, 0, S, S));
            }
        }
        var rtb = new RenderTargetBitmap(S * files.Length, S, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        using (var fs = File.Create(outPath)) enc.Save(fs);
    }
}
