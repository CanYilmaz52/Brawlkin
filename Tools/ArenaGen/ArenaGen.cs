using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

public struct V3
{
    public double r, g, b;
    public V3(double r, double g, double b) { this.r = r; this.g = g; this.b = b; }
    public static V3 operator +(V3 a, V3 b) { return new V3(a.r + b.r, a.g + b.g, a.b + b.b); }
    public static V3 operator *(V3 a, double k) { return new V3(a.r * k, a.g * k, a.b * k); }
    public static V3 operator *(V3 a, V3 b) { return new V3(a.r * b.r, a.g * b.g, a.b * b.b); }
    public static V3 Lerp(V3 a, V3 b, double t) { return a * (1 - t) + b * t; }
}

public static class ArenaGen
{
    public const int W = 1440, H = 2560;
    public const double PPU = 256.0;           // 10 world units tall, same density as the 256px unit sprites
    public const double AX = 2.35, AY = 4.0;   // floor half size (world units)
    public const double CR = 1.0, MOAT = 0.2;  // floor corner radius, lava moat width

    // ---------- noise ----------
    static double Hash(int x, int y, int s)
    {
        unchecked
        {
            uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)s * 2246822519u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777216.0;
        }
    }
    static double Clamp01(double x) { return x < 0 ? 0 : (x > 1 ? 1 : x); }
    static double SmoothStep(double a, double b, double x) { double t = Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
    static double Noise(double x, double y, int s)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
        double fx = x - ix, fy = y - iy;
        double a = Hash(ix, iy, s), b = Hash(ix + 1, iy, s), c = Hash(ix, iy + 1, s), d = Hash(ix + 1, iy + 1, s);
        double ux = fx * fx * (3 - 2 * fx), uy = fy * fy * (3 - 2 * fy);
        return a + (b - a) * ux + (c - a) * uy + (a - b - c + d) * ux * uy;
    }
    static double Fbm(double x, double y, int s)
    {
        double sum = 0, amp = 0.5, f = 1;
        for (int i = 0; i < 4; i++) { sum += amp * Noise(x * f, y * f, s + i * 17); f *= 2.03; amp *= 0.5; }
        return sum / 0.9375;
    }

    // Voronoi with exact distance to the cell border (world units).
    // dirx/diry: unit direction from the cell's center to the sample.
    static double Voronoi(double x, double y, double cs, int seed, out int idx, out int idy, out double f1, out double dirx, out double diry)
    {
        double px = x / cs, py = y / cs;
        int ix = (int)Math.Floor(px), iy = (int)Math.Floor(py);
        double fx = px - ix, fy = py - iy;
        double md = 8, mrx = 0, mry = 0; int mgx = 0, mgy = 0;
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                double ox = 0.12 + 0.76 * Hash(ix + i, iy + j, seed);
                double oy = 0.12 + 0.76 * Hash(ix + i, iy + j, seed + 101);
                double rx = i + ox - fx, ry = j + oy - fy;
                double d = rx * rx + ry * ry;
                if (d < md) { md = d; mrx = rx; mry = ry; mgx = i; mgy = j; }
            }
        double mb = 8;
        for (int j = -2; j <= 2; j++)
            for (int i = -2; i <= 2; i++)
            {
                int gx = mgx + i, gy = mgy + j;
                double ox = 0.12 + 0.76 * Hash(ix + gx, iy + gy, seed);
                double oy = 0.12 + 0.76 * Hash(ix + gx, iy + gy, seed + 101);
                double rx = gx + ox - fx, ry = gy + oy - fy;
                double ddx = rx - mrx, ddy = ry - mry;
                double dd = ddx * ddx + ddy * ddy;
                if (dd > 1e-5)
                {
                    double l = Math.Sqrt(dd);
                    double b = (0.5 * (mrx + rx)) * ddx / l + (0.5 * (mry + ry)) * ddy / l;
                    if (b < mb) mb = b;
                }
            }
        idx = ix + mgx; idy = iy + mgy;
        double ml = Math.Sqrt(md);
        f1 = ml * cs;
        dirx = ml > 1e-6 ? -mrx / ml : 0;
        diry = ml > 1e-6 ? -mry / ml : 0;
        return mb * cs;
    }

    static double RoundBox(double u, double v)
    {
        double qx = Math.Abs(u) - (AX - CR), qy = Math.Abs(v) - (AY - CR);
        double ox = Math.Max(qx, 0), oy = Math.Max(qy, 0);
        return Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0) - CR;
    }

    static V3 LavaRamp(double t)
    {
        V3 c0 = new V3(0.40, 0.04, 0.02), c1 = new V3(0.90, 0.22, 0.03), c2 = new V3(1.0, 0.56, 0.10), c3 = new V3(1.0, 0.90, 0.55);
        if (t < 0.33) return V3.Lerp(c0, c1, Clamp01(t / 0.33));
        if (t < 0.7) return V3.Lerp(c1, c2, (t - 0.33) / 0.37);
        return V3.Lerp(c2, c3, Clamp01((t - 0.7) / 0.3));
    }

    const double LX = -0.55, LY = 0.83; // light from the top left

    static V3 Floor(double u, double v, double d)
    {
        int cx, cy; double f1, dx, dy;
        double ed = Voronoi(u, v, 0.56, 11, out cx, out cy, out f1, out dx, out dy);
        double var = Hash(cx, cy, 77) - 0.5;
        double grout = 0.006 + 0.005 * Noise(u * 4, v * 4, 5);
        double stone = SmoothStep(grout, grout + 0.006, ed);

        double grain = (Fbm(u * 5, v * 5, 21) - 0.5) * 0.16 + (Hash((int)Math.Floor(u * PPU), (int)Math.Floor(v * PPU), 9) - 0.5) * 0.03;
        double shade = 1 + var * 0.16 + grain;
        double bev = 1 - SmoothStep(0, 0.06, ed - grout);
        shade += (dx * LX + dy * LY) * bev * 0.34;
        shade += 0.06 * (1 - Clamp01(f1 / 0.32));
        double cn = Noise(u * 7, v * 7, 31);
        double crack = (1 - SmoothStep(0.006, 0.014, Math.Abs(cn - 0.5))) * SmoothStep(0.55, 0.75, Noise(u * 1.7, v * 1.7, 41));
        shade *= 1 - 0.16 * crack;
        V3 sc = new V3(0.31, 0.28, 0.35) * shade;

        double tl = SmoothStep(0.3, 3.8, -v), tr = SmoothStep(0.3, 3.8, v);   // blue half at the bottom, red half on top
        sc = V3.Lerp(sc, sc * new V3(0.80, 0.95, 1.45), tl * 0.55);
        sc = V3.Lerp(sc, sc * new V3(1.40, 0.88, 0.85), tr * 0.55);

        double near = Math.Exp(Math.Min(d, 0) / 0.55);
        double g = Clamp01(near * (0.45 + 0.75 * Fbm(u * 2.2, v * 2.2, 51)));
        V3 groutC = V3.Lerp(new V3(0.15, 0.12, 0.18), LavaRamp(0.35 + 0.6 * g), SmoothStep(0.15, 0.9, g));
        sc = sc + new V3(0.55, 0.16, 0.04) * (Math.Exp(Math.Min(d, 0) / 0.28) * 0.55) + LavaRamp(0.5) * (bev * g * 0.25);
        V3 c = V3.Lerp(groutC, sc, stone);

        // faint carved centre ring and halfway line between the two halves
        double rr = Math.Sqrt(u * u + v * v);
        double ring = (1 - SmoothStep(0.008, 0.016, Math.Abs(rr - 0.8))) * (0.6 + 0.4 * Noise(u * 6, v * 6, 61));
        double line = (1 - SmoothStep(0.008, 0.016, Math.Abs(v))) * SmoothStep(0.78, 0.9, rr) * (1 - SmoothStep(AX - 0.4, AX - 0.1, Math.Abs(u))) * (0.6 + 0.4 * Noise(u * 6, v * 6, 63));
        return c * (1 - 0.28 * Math.Max(ring, line));
    }

    // Lava: dark cooled crust plates with glowing cracks; t = 0..1 across the channel,
    // the middle of the channel is more molten than its banks.
    static V3 Moat(double u, double v, double t)
    {
        int cx, cy; double f1, dx, dy;
        double ed = Voronoi(u, v, 0.17, 191, out cx, out cy, out f1, out dx, out dy);
        double open = Math.Sin(Math.PI * Clamp01(t)) * (0.35 + 0.65 * Fbm(u * 2.2, v * 2.2, 71));
        double heat = Clamp01(0.45 + 0.5 * open + 0.2 * (Fbm(u * 6, v * 6, 81) - 0.5));
        double crackW = 0.005 + 0.028 * open * open;
        double crack = 1 - SmoothStep(crackW, crackW + 0.008, ed);
        double var = Hash(cx, cy, 93);
        V3 crust = V3.Lerp(new V3(0.10, 0.05, 0.06), new V3(0.36, 0.09, 0.04), Clamp01(heat * 0.7 + var * 0.25))
                   * (0.8 + 0.3 * Noise(u * 25, v * 25, 95));
        // crust plates glow a little at their edges
        crust = crust + LavaRamp(0.5) * ((1 - SmoothStep(0, 0.03, ed - crackW)) * 0.35 * heat);
        return V3.Lerp(crust, LavaRamp(0.42 + 0.40 * heat), crack);
    }

    static V3 Rock(double u, double v, double dOut)
    {
        int cx, cy; double f1, dx, dy;
        double ed = Voronoi(u, v, 0.64, 131, out cx, out cy, out f1, out dx, out dy);
        double var = Hash(cx, cy, 141) - 0.5;
        double gap = 0.018 + 0.012 * Noise(u * 3, v * 3, 151);
        double m = SmoothStep(gap, gap + 0.010, ed);
        double h = Clamp01((ed - gap) / 0.22);
        double lit = dx * LX + dy * LY;
        double rim = (1 - SmoothStep(0, 0.035, ed - gap)) * Math.Max(lit, 0);
        double shade = 0.72 + var * 0.22 + lit * (1 - h) * 0.75 + h * 0.18 + rim * 0.7 + (Fbm(u * 6, v * 6, 161) - 0.5) * 0.28;
        V3 rc = new V3(0.23, 0.205, 0.30) * shade;
        double tl = SmoothStep(0.5, 4.6, -v), tr = SmoothStep(0.5, 4.6, v);
        rc = V3.Lerp(rc, rc * new V3(0.8, 0.95, 1.45), tl * 0.5);
        rc = V3.Lerp(rc, rc * new V3(1.35, 0.9, 0.95), tr * 0.5);
        double hot = Math.Exp(-dOut / 0.22);
        rc = rc + new V3(0.7, 0.22, 0.05) * (hot * 0.40 * (1 - h * 0.6));
        double gapHot = Clamp01(Math.Exp(-dOut / 0.45) * (0.2 + 1.0 * Noise(u * 2.5, v * 2.5, 171)));
        V3 gc = V3.Lerp(new V3(0.04, 0.03, 0.05), LavaRamp(0.5), SmoothStep(0.2, 0.9, gapHot));
        return V3.Lerp(gc, rc, m);
    }

    static V3 Shade(double u, double v)
    {
        const double aa = 1.5 / PPU;
        double d = RoundBox(u, v) + (Fbm(u * 1.4, v * 1.4, 3) - 0.5) * 0.18;
        V3 c;
        if (d < -aa) c = Floor(u, v, d);
        else
        {
            V3 fl = d < aa ? Floor(u, v, d) : new V3(0, 0, 0);
            V3 mo = Moat(u, v, d / MOAT);
            V3 outer = mo;
            if (d > MOAT - 2 * aa) outer = V3.Lerp(mo, Rock(u, v, Math.Max(0, d - MOAT)), SmoothStep(MOAT - aa, MOAT + aa, d));
            // lava rivers through the top and bottom walls
            double inlet = Math.Abs(u) - (0.28 + 0.16 * (Fbm(u * 2, v * 2, 7) - 0.5));
            double inletMask = SmoothStep(AY - 0.1, AY + 0.2, Math.Abs(v)) * (1 - SmoothStep(-aa, aa, inlet));
            if (inletMask > 0) outer = V3.Lerp(outer, Moat(u, v, 1 + inlet / 0.56), inletMask);
            c = V3.Lerp(fl, outer, SmoothStep(-aa, aa, d));
        }
        double ev = Math.Sqrt((u / 2.9) * (u / 2.9) + (v / 5.1) * (v / 5.1));
        return c * (1 - 0.45 * SmoothStep(0.75, 1.05, ev));
    }

    // ---------- decoration (WPF vector) ----------
    static double K { get { return PPU; } }
    static Point P(double u, double v) { return new Point(W / 2.0 + u * PPU, H / 2.0 - v * PPU); }
    static Color Rgb(double r, double g, double b, double a)
    {
        return Color.FromArgb((byte)(Clamp01(a) * 255), (byte)(Clamp01(r) * 255), (byte)(Clamp01(g) * 255), (byte)(Clamp01(b) * 255));
    }
    static Color Rgb(double r, double g, double b) { return Rgb(r, g, b, 1); }
    static Brush Solid(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
    static Pen Outline(double t) { var p = new Pen(Solid(Rgb(0.06, 0.04, 0.08)), t); p.LineJoin = PenLineJoin.Round; p.Freeze(); return p; }
    static Brush Linear(Point a, Point b, params Color[] cols)
    {
        var br = new LinearGradientBrush();
        br.MappingMode = BrushMappingMode.Absolute;
        br.StartPoint = a; br.EndPoint = b;
        for (int i = 0; i < cols.Length; i++) br.GradientStops.Add(new GradientStop(cols[i], cols.Length == 1 ? 0 : (double)i / (cols.Length - 1)));
        br.Freeze(); return br;
    }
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

    static void Glow(DrawingContext dc, Point c, double rx, double ry, Color col, double a)
    {
        var b = new RadialGradientBrush();
        b.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(a * 255), col.R, col.G, col.B), 0));
        b.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(a * 0.45 * 255), col.R, col.G, col.B), 0.35));
        b.GradientStops.Add(new GradientStop(Color.FromArgb(0, col.R, col.G, col.B), 1));
        b.Freeze();
        dc.DrawEllipse(b, null, c, rx, ry);
    }

    static Geometry Flame(Point b, double w, double h, double lean)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            Point tip = new Point(b.X + lean * w, b.Y - h);
            c.BeginFigure(new Point(b.X - w / 2, b.Y), true, true);
            c.BezierTo(new Point(b.X - w * 0.62, b.Y - h * 0.45), new Point(tip.X - w * 0.25, tip.Y + h * 0.35), tip, true, true);
            c.BezierTo(new Point(tip.X + w * 0.12, tip.Y + h * 0.3), new Point(b.X + w * 0.66, b.Y - h * 0.42), new Point(b.X + w / 2, b.Y), true, true);
            c.BezierTo(new Point(b.X + w * 0.3, b.Y + w * 0.22), new Point(b.X - w * 0.3, b.Y + w * 0.22), new Point(b.X - w / 2, b.Y), true, true);
        }
        g.Freeze(); return g;
    }

    static void Brazier(DrawingContext dc, double u, double v, double s)
    {
        Point b = P(u, v);
        double k = K * s;
        Glow(dc, new Point(b.X, b.Y - 0.15 * k), 1.15 * k, 0.95 * k, Rgb(1, 0.5, 0.12), 0.42);
        dc.DrawEllipse(Solid(Rgb(0, 0, 0, 0.45)), null, new Point(b.X + 0.06 * k, b.Y + 0.47 * k), 0.34 * k, 0.10 * k);
        // column
        double top = b.Y + 0.06 * k, bot = b.Y + 0.44 * k;
        Brush stoneBr = Linear(new Point(b.X - 0.22 * k, 0), new Point(b.X + 0.22 * k, 0), Rgb(0.50, 0.47, 0.58), Rgb(0.34, 0.31, 0.41), Rgb(0.17, 0.15, 0.22));
        dc.DrawGeometry(stoneBr, Outline(5), Poly(new Point(b.X - 0.17 * k, top), new Point(b.X + 0.17 * k, top), new Point(b.X + 0.21 * k, bot), new Point(b.X - 0.21 * k, bot)));
        Pen mortar = Outline(3.5);
        dc.DrawLine(mortar, new Point(b.X - 0.185 * k, b.Y + 0.19 * k), new Point(b.X + 0.185 * k, b.Y + 0.19 * k));
        dc.DrawLine(mortar, new Point(b.X - 0.20 * k, b.Y + 0.315 * k), new Point(b.X + 0.20 * k, b.Y + 0.315 * k));
        dc.DrawLine(mortar, new Point(b.X - 0.03 * k, top), new Point(b.X - 0.03 * k, b.Y + 0.19 * k));
        dc.DrawLine(mortar, new Point(b.X + 0.07 * k, b.Y + 0.19 * k), new Point(b.X + 0.07 * k, b.Y + 0.315 * k));
        dc.DrawLine(mortar, new Point(b.X - 0.09 * k, b.Y + 0.315 * k), new Point(b.X - 0.09 * k, bot));
        // foot
        dc.DrawRoundedRectangle(Linear(new Point(b.X - 0.27 * k, 0), new Point(b.X + 0.27 * k, 0), Rgb(0.46, 0.43, 0.54), Rgb(0.20, 0.18, 0.26)), Outline(5),
            new Rect(b.X - 0.27 * k, bot - 0.02 * k, 0.54 * k, 0.09 * k), 0.03 * k, 0.03 * k);
        // bowl
        dc.DrawRoundedRectangle(Linear(new Point(b.X - 0.29 * k, 0), new Point(b.X + 0.29 * k, 0), Rgb(0.52, 0.49, 0.60), Rgb(0.22, 0.20, 0.28)), Outline(5),
            new Rect(b.X - 0.29 * k, b.Y - 0.02 * k, 0.58 * k, 0.12 * k), 0.05 * k, 0.05 * k);
        dc.DrawEllipse(Linear(new Point(0, b.Y - 0.1 * k), new Point(0, b.Y + 0.1 * k), Rgb(0.60, 0.57, 0.68), Rgb(0.30, 0.28, 0.36)), Outline(5), b, 0.29 * k, 0.09 * k);
        var ember = new RadialGradientBrush(Rgb(1, 0.85, 0.35), Rgb(0.55, 0.08, 0.02)); ember.Freeze();
        dc.DrawEllipse(ember, null, b, 0.23 * k, 0.06 * k);
        // fire
        Point fb = new Point(b.X, b.Y - 0.01 * k);
        dc.DrawGeometry(Solid(Rgb(0.92, 0.28, 0.05)), null, Flame(new Point(fb.X - 0.09 * k, fb.Y), 0.20 * k, 0.40 * k, -0.25));
        dc.DrawGeometry(Solid(Rgb(0.92, 0.28, 0.05)), null, Flame(new Point(fb.X + 0.10 * k, fb.Y), 0.18 * k, 0.34 * k, 0.3));
        dc.DrawGeometry(Solid(Rgb(0.97, 0.36, 0.06)), null, Flame(fb, 0.38 * k, 0.66 * k, 0.05));
        dc.DrawGeometry(Solid(Rgb(1.0, 0.64, 0.14)), null, Flame(new Point(fb.X, fb.Y - 0.01 * k), 0.27 * k, 0.47 * k, 0.08));
        dc.DrawGeometry(Solid(Rgb(1.0, 0.93, 0.62)), null, Flame(new Point(fb.X, fb.Y - 0.02 * k), 0.15 * k, 0.26 * k, 0.1));
        // sparks
        double[,] sp = { { -0.12, 0.78 }, { 0.16, 0.86 }, { 0.04, 0.98 }, { -0.2, 0.95 } };
        for (int i = 0; i < sp.GetLength(0); i++)
            dc.DrawEllipse(Solid(Rgb(1, 0.75, 0.3, 0.9)), null, new Point(b.X + sp[i, 0] * k, b.Y - sp[i, 1] * k), 0.018 * k, 0.018 * k);
    }

    static void Banner(DrawingContext dc, double u, double v, double s, Color cloth, int dir)
    {
        Point t = P(u, v);
        double k = K * s;
        // shadow on the ground
        dc.DrawEllipse(Solid(Rgb(0, 0, 0, 0.4)), null, new Point(t.X + 0.04 * k, t.Y + 1.0 * k), 0.12 * k, 0.04 * k);
        // pole
        dc.DrawRectangle(Linear(new Point(t.X - 0.03 * k, 0), new Point(t.X + 0.03 * k, 0), Rgb(0.55, 0.36, 0.20), Rgb(0.24, 0.13, 0.07)), Outline(4),
            new Rect(t.X - 0.03 * k, t.Y, 0.06 * k, 1.0 * k));
        // crossbar
        double x0 = dir > 0 ? t.X - 0.06 * k : t.X - 0.40 * k;
        dc.DrawRoundedRectangle(Linear(new Point(0, t.Y + 0.04 * k), new Point(0, t.Y + 0.1 * k), Rgb(0.55, 0.36, 0.20), Rgb(0.26, 0.15, 0.08)), Outline(4),
            new Rect(x0, t.Y + 0.05 * k, 0.46 * k, 0.055 * k), 0.02 * k, 0.02 * k);
        // cloth
        double cx0 = dir > 0 ? t.X + 0.03 * k : t.X - 0.35 * k, cw = 0.32 * k;
        double cy0 = t.Y + 0.10 * k, cy1 = t.Y + 0.74 * k;
        Color dark = Color.FromRgb((byte)(cloth.R * 0.45), (byte)(cloth.G * 0.45), (byte)(cloth.B * 0.45));
        Color mid = Color.FromRgb((byte)(cloth.R * 0.75), (byte)(cloth.G * 0.75), (byte)(cloth.B * 0.75));
        Color light = Color.FromRgb((byte)Math.Min(255, cloth.R * 1.1 + 25), (byte)Math.Min(255, cloth.G * 1.1 + 25), (byte)Math.Min(255, cloth.B * 1.1 + 25));
        Brush clothBr = Linear(new Point(cx0, 0), new Point(cx0 + cw, 0), dark, light, mid, light, cloth, dark);
        dc.DrawGeometry(clothBr, Outline(5), Poly(new Point(cx0, cy0), new Point(cx0 + cw, cy0), new Point(cx0 + cw, cy1),
            new Point(cx0 + cw * 0.75, cy1 - 0.07 * k), new Point(cx0 + cw * 0.5, cy1), new Point(cx0 + cw * 0.25, cy1 - 0.07 * k), new Point(cx0, cy1)));
        Brush gold = Linear(new Point(0, cy0), new Point(0, cy0 + 0.05 * k), Rgb(1.0, 0.86, 0.40), Rgb(0.78, 0.52, 0.12));
        dc.DrawRectangle(gold, Outline(3), new Rect(cx0, cy0, cw, 0.05 * k));
        // emblem: ring with a diamond
        Point e = new Point(cx0 + cw / 2, cy0 + 0.30 * k);
        var ringPen = new Pen(gold, 0.028 * k); ringPen.Freeze();
        dc.DrawEllipse(null, ringPen, e, 0.085 * k, 0.085 * k);
        dc.DrawGeometry(gold, null, Poly(new Point(e.X, e.Y - 0.06 * k), new Point(e.X + 0.04 * k, e.Y), new Point(e.X, e.Y + 0.06 * k), new Point(e.X - 0.04 * k, e.Y)));
        dc.DrawEllipse(gold, Outline(3), new Point(t.X, t.Y), 0.045 * k, 0.045 * k);
    }

    static void Crystals(DrawingContext dc, double u, double v, double s, double hueShift)
    {
        Point b = P(u, v);
        double k = K * s;
        Color glow = Rgb(0.75 + hueShift * 0.2, 0.35, 1.0 - hueShift * 0.3);
        Glow(dc, new Point(b.X, b.Y - 0.25 * k), 0.75 * k, 0.6 * k, glow, 0.30);
        dc.DrawEllipse(Solid(Rgb(0.08, 0.06, 0.1, 0.8)), null, new Point(b.X, b.Y + 0.02 * k), 0.30 * k, 0.08 * k);
        double[,] sh = { { -38, 0.30, 0.11, -0.10 }, { 30, 0.34, 0.12, 0.10 }, { -12, 0.62, 0.16, -0.02 }, { 14, 0.44, 0.13, 0.05 }, { -62, 0.20, 0.08, -0.17 } };
        Color lightC = Rgb(0.90 + hueShift * 0.1, 0.70, 1.0 - hueShift * 0.2);
        Color midC = Rgb(0.62 + hueShift * 0.25, 0.30, 0.92 - hueShift * 0.3);
        Color darkC = Rgb(0.30 + hueShift * 0.15, 0.10, 0.52 - hueShift * 0.2);
        for (int i = 0; i < sh.GetLength(0); i++)
        {
            double a = sh[i, 0] * Math.PI / 180, L = sh[i, 1] * k, w = sh[i, 2] * k;
            Point o = new Point(b.X + sh[i, 3] * k, b.Y);
            Func<double, double, Point> R = (x, y) => new Point(o.X + x * Math.Cos(a) - y * Math.Sin(a), o.Y + x * Math.Sin(a) + y * Math.Cos(a));
            dc.DrawGeometry(Solid(midC), Outline(4), Poly(R(-w / 2, 0), R(-w / 2, -L * 0.75), R(0, -L), R(w / 2, -L * 0.75), R(w / 2, 0)));
            dc.DrawGeometry(Solid(lightC), null, Poly(R(-w / 2 + 2, -2), R(-w / 2 + 2, -L * 0.74), R(0, -L + 3), R(0, -2)));
            dc.DrawGeometry(Solid(darkC), null, Poly(R(w * 0.18, -2), R(w * 0.18, -L * 0.8), R(w / 2 - 2, -L * 0.74), R(w / 2 - 2, -2)));
            var hl = new Pen(Solid(Rgb(1, 1, 1, 0.7)), 0.012 * k); hl.Freeze();
            dc.DrawLine(hl, R(-w * 0.28, -L * 0.15), R(-w * 0.28, -L * 0.6));
        }
    }

    public static void Run(string outPath)
    {
        var px = new byte[W * H * 4];
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                double u = (x + 0.5 - W / 2.0) / PPU, v = (H / 2.0 - y - 0.5) / PPU;
                V3 c = Shade(u, v);
                int i = (y * W + x) * 4;
                px[i] = (byte)(Clamp01(c.b) * 255); px[i + 1] = (byte)(Clamp01(c.g) * 255); px[i + 2] = (byte)(Clamp01(c.r) * 255); px[i + 3] = 255;
            }
        });
        var baseImg = BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgra32, null, px, W * 4);
        baseImg.Freeze();

        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawImage(baseImg, new Rect(0, 0, W, H));
            Color blue = Rgb(0.16, 0.36, 0.92), red = Rgb(0.90, 0.16, 0.16);
            foreach (int sx in new[] { -1, 1 })
            {
                Crystals(dc, sx * 0.95, 4.72, 0.48, 1);
                Crystals(dc, sx * 1.05, -4.80, 0.50, 0);
                Banner(dc, sx * 2.62, 4.88, 0.85, red, -sx);
                Banner(dc, sx * 2.62, -3.88, 0.85, blue, -sx);
                Brazier(dc, sx * 1.95, 4.36, 0.85);
                Brazier(dc, sx * 1.95, -4.42, 0.85);
            }
        }
        var rtb = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        using (var fs = File.Create(outPath)) enc.Save(fs);
    }
}
