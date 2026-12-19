using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// The native pet remains the drag target. Its window is clipped only while
// this process draws, and only at pixels that would expose a second pose.
sealed class NativeMask : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    struct Rect
    {
        public int l, t, r, b;
    }

    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr w, out Rect rect);
    [DllImport("user32.dll")]
    static extern int GetWindowRgn(IntPtr w, IntPtr region);
    [DllImport("user32.dll")]
    static extern int SetWindowRgn(IntPtr w, IntPtr region, bool redraw);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr w, out int pid);
    [DllImport("gdi32.dll")]
    static extern IntPtr CreateRectRgn(int x, int y, int r, int b);
    [DllImport("gdi32.dll")]
    static extern bool SetRectRgn(IntPtr h, int x, int y, int r, int b);
    [DllImport("gdi32.dll")]
    static extern int CombineRgn(IntPtr dest, IntPtr a, IntPtr b, int op);
    [DllImport("gdi32.dll")]
    static extern bool EqualRgn(IntPtr a, IntPtr b);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr handle);
    internal Recovery Guard;
    IntPtr window, expected;
    Rectangle target;
    Size outer;
    bool[] solid;
    long checkAt;
    public void Include(Bitmap frame, bool first)
    {
        int width = frame.Width, height = frame.Height;
        if (first)
            solid = new bool[width * height];
        var bits = frame.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        try
        {
            var data = new byte[bits.Stride * height];
            Marshal.Copy(bits.Scan0, data, 0, data.Length);
            for (int p = 0; p < solid.Length; p++)
                solid[p] = (first || solid[p]) && data[p * 4 + 3] == 255;
        }
        finally
        {
            frame.UnlockBits(bits);
        }
    }

    bool SameHost(IntPtr h)
    {
        int pid;
        return h != IntPtr.Zero && GetWindowThreadProcessId(h, out pid) != 0 && pid == PetWindow.HostPid;
    }

    // 0 = no application-defined region, 1 = ours, -1 = another owner's.
    int State(IntPtr h)
    {
        IntPtr current = CreateRectRgn(0, 0, 0, 0);
        if (current == IntPtr.Zero)
            return -1;
        try
        {
            if (GetWindowRgn(h, current) == 0)
                return 0;
            return window == h && expected != IntPtr.Zero && EqualRgn(current, expected) ? 1 : -1;
        }
        finally
        {
            DeleteObject(current);
        }
    }

    [DllImport("gdi32.dll")]
    static extern bool PtInRegion(IntPtr r, int x, int y);
    public bool Hit(Point cursor, Rectangle bounds)
    {
        return expected != IntPtr.Zero && bounds.Contains(cursor) &&
            PtInRegion(expected, target.X + cursor.X - bounds.X, target.Y + cursor.Y - bounds.Y);
    }
    public void Restore()
    {
        if (window == IntPtr.Zero)
            return;
        if (SameHost(window) && State(window) == 1 && SetWindowRgn(window, IntPtr.Zero, true) == 0)
            return;
        DeleteObject(expected);
        window = expected = IntPtr.Zero;
    }

    public void Dispose()
    {
        Restore();
    }

    public bool Ensure(IntPtr h, Rectangle box, long now)
    {
        if (window != h)
            Restore();
        Rect r;
        if (!SameHost(h) || !GetWindowRect(h, out r))
            return false;
        box.Offset(-r.l, -r.t);
        var size = new Size(r.r - r.l, r.b - r.t);
        if (!new Rectangle(Point.Empty, size).Contains(box))
            return false;
        bool same = h == window && box == target && size == outer;
        if (same && now < checkAt)
            return true;
        int state = State(h);
        if (state < 0)
            return false;
        checkAt = now + 220;
        if (same && state == 1)
            return true;
        IntPtr full = CreateRectRgn(0, 0, size.Width, size.Height);
        IntPtr part = CreateRectRgn(box.Left - 1, box.Top - 1, box.Right + 1, box.Bottom + 1);
        IntPtr copy = CreateRectRgn(0, 0, 0, 0);
        try
        {
            if (full == IntPtr.Zero || part == IntPtr.Zero || copy == IntPtr.Zero || CombineRgn(full, full, part, 4) == 0)
                return false;
            int w = box.Width, kept = 0;
            for (int y = 1; y < box.Height - 1; y++)
            {
                int begin = -1;
                for (int x = 0; x <= w; x++)
                {
                    int p = y * w + x;
                    if (x < w && solid[p] && solid[p - w] && solid[p + w])
                    {
                        if (begin < 0)
                            begin = x;
                        continue;
                    }

                    if (begin >= 0 && x - begin >= 5)
                    {
                        if (!SetRectRgn(part, box.Left + begin + 1, box.Top + y, box.Left + x - 1, box.Top + y + 1) || CombineRgn(full, full, part, 2) == 0)
                            return false;
                        kept += x - begin - 2;
                    }

                    begin = -1;
                }
            }

            // Win32 takes ownership of full on success. Keep a private copy
            // so another program's region is never removed during cleanup.
            if (kept < w * box.Height / 12 || CombineRgn(copy, full, IntPtr.Zero, 5) == 0 || (Guard != null && !Guard.Record(h, copy)) || SetWindowRgn(h, full, true) == 0)
                return false;
            full = IntPtr.Zero;
            if (expected != IntPtr.Zero)
                DeleteObject(expected);
            window = h;
            expected = copy;
            copy = IntPtr.Zero;
            target = box;
            outer = size;
            return State(h) == 1;
        }
        finally
        {
            if (full != IntPtr.Zero)
                DeleteObject(full);
            if (copy != IntPtr.Zero)
                DeleteObject(copy);
            if (part != IntPtr.Zero)
                DeleteObject(part);
        }
    }
}
