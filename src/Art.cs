using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

static class Art
{
    public static Bitmap Render(Image strip, int i, int w, int h, Image groom = null, Image life = null, Image atlas = null)
    {
        var dest = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(dest))
        {
            g.Clear(Color.Transparent);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.ScaleTransform(w / 192f, h / 208f);
            int dy = 0, row = 0;
            if (i >= 6 && i < 15)
            {
                strip = groom;
                if (i == 6)
                    dy = 3;
                if (i == 7)
                    dy = -2;
                i -= 6;
            }
            else if (i >= 31)
            {
                strip = atlas;
                if (i < 35) i -= 31;
                else if (i < 39) { row = 4; i -= 35; }
                else { i -= 39; row = 9 + i / 8; i %= 8; }
            }
            else if (i >= 15)
            {
                strip = life;
                i -= 15;
            }

            g.DrawImage(strip, new Rectangle(0, dy, 192, 208), 192 * i, 208 * row, 192, 208, GraphicsUnit.Pixel);
        }

        // Stabilize near-solid interior pixels for the shared drag target.
        var bits = dest.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, dest.PixelFormat);
        try
        {
            var bytes = new byte[bits.Stride * h];
            Marshal.Copy(bits.Scan0, bytes, 0, bytes.Length);
            for (int p = 0; p < bytes.Length; p += 4)
            {
                int a = bytes[p + 3];
                if (a < 238 || a == 255)
                    continue;
                for (int k = p; k < p + 3; k++)
                    bytes[k] = (byte)Math.Min(255, (bytes[k] * 255 + a / 2) / a);
                bytes[p + 3] = 255;
            }

            Marshal.Copy(bytes, 0, bits.Scan0, bytes.Length);
        }
        finally
        {
            dest.UnlockBits(bits);
        }

        return dest;
    }
}
