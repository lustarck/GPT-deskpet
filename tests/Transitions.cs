using System;
using System.Drawing;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;

static class Activity
{
    public static volatile int value;
    public static string Db()
    {
        return Application.ExecutablePath;
    }

    public static int Count(string s)
    {
        return value;
    }

    public static bool Selected()
    {
        return true;
    }
}

static class PetWindow
{
    public static bool Suitable(IntPtr h){return h==Window;}
    internal static int HostPid;
    internal static IntPtr Window;
    internal static Rectangle Box;
    public static void SetProcessDpiAwarenessContext(IntPtr i)
    {
    }

    public static bool Available(IntPtr i)
    {
        return i != IntPtr.Zero;
    }

    public static IntPtr Find()
    {
        return Window;
    }

    public static Rectangle Locate(IntPtr i)
    {
        return Box;
    }
}

static class Transitions
{
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]
    static extern int GetWindowRgn(IntPtr h, IntPtr r);
    [DllImport("gdi32.dll")]
    static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")]
    static extern bool PtInRegion(IntPtr region, int x, int y);

    static void CheckRegion(bool active)
    {
        IntPtr region = CreateRectRgn(0, 0, 0, 0);
        try
        {
            int state = GetWindowRgn(PetWindow.Window, region);
            if (!active && state != 0) throw new Exception("Native pet was not restored");
            if (!active) return;
            if (state != 3 || !PtInRegion(region, 75, 54) || !PtInRegion(region, 75, 160))
                throw new Exception("Missing drag target or toolbar");
            using (var strip = new Bitmap("assets/Typing.png"))
            using (var atlas = new Bitmap("assets/gpt-dragon/spritesheet.png"))
            using (var life = new Bitmap("assets/Life.png"))
            using (var groom = new Bitmap("assets/Groom.png"))
            {
                for (int i = 0; i < Motion.TotalImages; i++)
                using (var pose = Art.Render(strip, i, 113, 122, groom, life, atlas))
                {
                    int transparent = 0;
                    for (int y = 0; y < pose.Height; y++)
                    for (int x = 0; x < pose.Width; x++)
                    {
                        int alpha = pose.GetPixel(x, y).A;
                        if (alpha == 0) transparent++;
                        if (alpha < 255 && PtInRegion(region, 20 + x, 20 + y))
                            throw new Exception("Underlying pet exposed at frame " + i);
                    }
                    if (transparent < 5000) throw new Exception("Opaque backdrop at frame " + i);
                }
            }
        }
        finally { DeleteObject(region); }
    }
    static void Check(FocusPet pet, int count, int ms, bool visible, bool continuous)
    {
        Activity.value = count;
        var watch = Stopwatch.StartNew();
        int seen = 0;
        while (watch.ElapsedMilliseconds < ms)
        {
            Application.DoEvents();
            bool v = IsWindowVisible(pet.Handle);
            if (v)
                seen++;
            if (continuous && !v)
                throw new Exception("Lost the animation between tasks");
            Thread.Sleep(10);
        }

        bool final = IsWindowVisible(pet.Handle);
        Console.WriteLine("count " + count + "   visible " + final + "   samples " + seen);
        if (visible != final)
            throw new Exception("Incorrect final state");
    }

    [STAThread]
    static void Main()
    {
        using (var native = new Form { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(-28000, -28000, 220, 220) })
        {
            PetWindow.Window = native.Handle;
            PetWindow.HostPid = Process.GetCurrentProcess().Id;
            PetWindow.Box = new Rectangle(native.Left + 20, native.Top + 20, 113, 122);
            using (var f = new FocusPet(Process.GetCurrentProcess()))
            {
                Check(f, 0, 550, false, false);
                Check(f, 2, 1250, true, false);
                CheckRegion(true);
                Check(f, 1, 3200, true, true);
                Check(f, 0, 2600, false, false);
                CheckRegion(false);
                Check(f, 1, 1150, true, false);
                Check(f, 0, 2600, false, false);
                Check(f, 1, 1150, true, false);
            }
            CheckRegion(false);
            Console.WriteLine("PASS 55 transparent frames, hit testing, idle and exit cleanup");
        }
    }
}
