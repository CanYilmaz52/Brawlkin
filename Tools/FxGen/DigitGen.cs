using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Paints the damage-number glyphs (0-9, minus, plus) from the Lilita One font with a thick dark
// outline, a soft drop shadow and a white-to-grey fill. The fill is near white so the game can
// tint it per number type (damage, crit, heal) with SpriteRenderer.color.
// Every glyph shares one cell height and baseline, so they line up when placed side by side.
public static class DigitGen
{
    const double Em = 150;        // font size in px
    const double OutlineW = 18;   // outline thickness in px
    const double Pad = 14;

    public static void Run(string fontFile, string outDir)
    {
        Directory.CreateDirectory(outDir);
        var family = new FontFamily(new Uri(Path.GetDirectoryName(Path.GetFullPath(fontFile)) + "\\"), "./#Lilita One");
        var typeface = new Typeface(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        string chars = "0123456789-+";
        string[] names = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "minus", "plus" };
        var geos = new Geometry[chars.Length];
        double top = double.MaxValue, bottom = double.MinValue;
        for (int i = 0; i < chars.Length; i++)
        {
            var ft = new FormattedText(chars[i].ToString(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, Em, Brushes.White, 1.0);
            geos[i] = ft.BuildGeometry(new Point(0, 0));
            if (i < 10) { top = Math.Min(top, geos[i].Bounds.Top); bottom = Math.Max(bottom, geos[i].Bounds.Bottom); }
        }
        double cellH = Math.Ceiling(bottom - top + OutlineW + Pad * 2 + 8);

        var outlinePen = new Pen(new SolidColorBrush(Color.FromRgb(36, 18, 30)), OutlineW) { LineJoin = PenLineJoin.Round };
        var shadowPen = new Pen(new SolidColorBrush(Color.FromArgb(110, 0, 0, 0)), OutlineW) { LineJoin = PenLineJoin.Round };
        for (int i = 0; i < chars.Length; i++)
        {
            Rect b = geos[i].Bounds;
            int w = (int)Math.Ceiling(b.Width + OutlineW + Pad * 2);
            double ox = Pad + OutlineW / 2 - b.Left;
            double oy = Pad + OutlineW / 2 - top;
            var fill = new LinearGradientBrush(Color.FromRgb(255, 255, 255), Color.FromRgb(200, 200, 212), new Point(0, 0), new Point(0, 1));

            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.PushTransform(new TranslateTransform(ox, oy + 7));
                dc.DrawGeometry(shadowPen.Brush, shadowPen, geos[i]);
                dc.Pop();
                dc.PushTransform(new TranslateTransform(ox, oy));
                dc.DrawGeometry(null, outlinePen, geos[i]);
                dc.DrawGeometry(fill, null, geos[i]);
                // small shine on the upper part of the glyph
                var shine = new LinearGradientBrush(Color.FromArgb(120, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), new Point(0, 0), new Point(0, 0.5));
                dc.DrawGeometry(shine, null, geos[i]);
                dc.Pop();
            }
            var rtb = new RenderTargetBitmap(w, (int)cellH, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var fs = File.Create(Path.Combine(outDir, "Digit_" + names[i] + ".png"))) enc.Save(fs);
        }
    }
}
