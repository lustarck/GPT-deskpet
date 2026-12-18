using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

static class Art
{
    static Color Rgb(int r, int g, int b)
    {
        return Color.FromArgb(r, g, b);
    }

    static void Star(Graphics g, float x, float y, float r, Color color)
    {
        using (var b = new SolidBrush(color))
        {
            float a = r * .26f;
            g.FillPolygon(b, new[] { new PointF(x, y - r), new PointF(x + a, y - a), new PointF(x + r, y), new PointF(x + a, y + a), new PointF(x, y + r), new PointF(x - a, y + a), new PointF(x - r, y), new PointF(x - a, y - a) });
        }
    }

    public static Bitmap Render(Image strip, int i, int w, int h)
    {
        var dest = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(dest))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.ScaleTransform(w / 192f, h / 208f);
            // A scalloped night sky behind the laptop covers the underlying idle and gaze poses.
            using (var outline = new GraphicsPath())
            {
                outline.AddBezier(7, 122, 4, 92, 12, 70, 30, 60);
                outline.AddBezier(30, 60, 20, 15, 56, -4, 87, 8);
                outline.AddBezier(87, 8, 126, -10, 174, 10, 166, 59);
                outline.AddBezier(166, 59, 187, 73, 190, 117, 181, 141);
                outline.AddBezier(181, 141, 194, 179, 162, 210, 133, 204);
                outline.AddBezier(133, 204, 110, 208, 81, 207, 62, 204);
                outline.AddBezier(62, 204, 18, 207, -3, 171, 7, 122);
                outline.CloseFigure();
                using (var fill = new LinearGradientBrush(new Rectangle(0, 0, 192, 208), Rgb(36, 32, 67), Rgb(81, 70, 127), 90f))
                using (var edge = new Pen(Rgb(179, 165, 237), 2.2f))
                {
                    g.FillPath(fill, outline);
                    g.DrawPath(edge, outline);
                }
            }

            Star(g, 39, 49, 6, Rgb(241, 220, 172));
            Star(g, 156, 39, 4, Rgb(206, 234, 255));
            Star(g, 24, 95, 3, Rgb(195, 179, 239));
            Star(g, 169, 86, 6, Rgb(247, 229, 184));
            Star(g, 23, 155, 4, Rgb(227, 208, 255));
            Star(g, 170, 159, 3, Rgb(218, 227, 253));
            using (var sh = new SolidBrush(Color.FromArgb(75, 18, 13, 49)))
                g.FillEllipse(sh, 43, 183, 112, 17);
            g.DrawImage(strip, new Rectangle(0, 0, 192, 208), 192 * i, 0, 192, 208, GraphicsUnit.Pixel);
        }

        return dest;
    }
}
