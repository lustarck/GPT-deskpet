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
    internal static int HostPid;
    public static void SetProcessDpiAwarenessContext(IntPtr i)
    {
    }

    public static bool Available(IntPtr i)
    {
        return i != IntPtr.Zero;
    }

    public static IntPtr Find()
    {
        return new IntPtr(1);
    }

    public static Rectangle Locate(IntPtr i)
    {
        return new Rectangle(-28000, -28000, 113, 122);
    }
}

static class Transitions
{
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr h);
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
        using (var f = new FocusPet(Process.GetCurrentProcess()))
        {
            Check(f, 0, 550, false, false);
            Check(f, 2, 1250, true, false);
            Check(f, 1, 3200, true, true);
            Check(f, 0, 1100, false, false);
            Check(f, 1, 1150, true, false);
            Check(f, 0, 1100, false, false);
        }
    }
}
