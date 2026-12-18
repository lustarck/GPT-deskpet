using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading;

sealed class FocusPet : Form
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct Blend
    {
        public byte op, flags, alpha, format;
    }

    [DllImport("user32.dll")]
    static extern bool UpdateLayeredWindow(IntPtr h, IntPtr screen, ref Point dst, ref Size size, IntPtr dc, ref Point src, int key, ref Blend b, int flags);
    [DllImport("gdi32.dll")]
    static extern IntPtr CreateCompatibleDC(IntPtr h);
    [DllImport("gdi32.dll")]
    static extern IntPtr SelectObject(IntPtr dc, IntPtr bitmap);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")]
    static extern bool DeleteDC(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr h, int command);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int ht, uint flags);
    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int key);
    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000 | 8;
            return p;
        }
    }

    protected override bool ShowWithoutActivation
    {
        get
        {
            return true;
        }
    }

    readonly Bitmap strip;
    readonly IntPtr[] bitmaps = new IntPtr[6];
    readonly NotifyIcon tray = new NotifyIcon();
    readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly Process host;
    long nextHostCheck;
    Icon trayIcon;
    Size cached;
    Rectangle prev;
    int frame = -1;
    bool shown;
    volatile bool stopping;
    long start, top;
    class Sample
    {
        public IntPtr owner;
        public Rectangle rect;
        public int count;
        public long when;
    }

    volatile Sample latest = new Sample();
    void Watch()
    {
        IntPtr h = IntPtr.Zero;
        string file = null;
        long next = 0;
        int count = 0;
        while (!stopping)
        {
            int wait = 430;
            try
            {
                if (!PetWindow.Available(h))
                    h = PetWindow.Find();
                if (h == IntPtr.Zero)
                {
                    latest = new Sample();
                    wait = 1700;
                    next = 0;
                }
                else
                {
                    if (clock.ElapsedMilliseconds >= next)
                    {
                        if (file == null || !File.Exists(file))
                            file = Activity.Db();
                        count = Activity.Selected() ? Activity.Count(file) : 0;
                        if (count < 0)
                        {
                            file = null;
                            throw new IOException();
                        }

                        next = clock.ElapsedMilliseconds + 350;
                    }

                    var bounds = count == 0 ? Rectangle.Empty : PetWindow.Locate(h);
                    latest = new Sample
                    {
                        owner = h,
                        rect = bounds,
                        count = count,
                        when = clock.ElapsedMilliseconds
                    };
                    if (count > 0)
                        wait = (GetAsyncKeyState(1) & 0x8000) != 0 ? 45 : 140;
                }
            }
            catch
            {
                // A temporary SQLite lock or a recreating UI should not cause flicker.
                file = null;
                next = 0;
                h = IntPtr.Zero;
                wait = 380;
            }

            Thread.Sleep(wait);
        }
    }

    void ClearFrames()
    {
        for (int i = 0; i < 6; i++)
        {
            if (bitmaps[i] != IntPtr.Zero)
                DeleteObject(bitmaps[i]);
            bitmaps[i] = IntPtr.Zero;
        }

        cached = Size.Empty;
    }

    void Render(Rectangle r, int index)
    {
        if (cached != r.Size)
        {
            ClearFrames();
            for (int i = 0; i < 6; i++)
                using (var im = Art.Render(strip, i, r.Width, r.Height))
                {
                    bitmaps[i] = im.GetHbitmap(Color.FromArgb(0));
                }

            cached = r.Size;
        }

        IntPtr mem = CreateCompatibleDC(IntPtr.Zero), old = SelectObject(mem, bitmaps[index]);
        try
        {
            var blend = new Blend
            {
                alpha = 255,
                format = 1
            };
            Point pos = r.Location, zero = Point.Empty;
            Size size = r.Size;
            if (!UpdateLayeredWindow(Handle, IntPtr.Zero, ref pos, ref size, mem, ref zero, 0, ref blend, 2))
                return;
            frame = index;
            prev = r;
        }
        finally
        {
            SelectObject(mem, old);
            DeleteDC(mem);
        }

        if (!shown)
        {
            ShowWindow(Handle, 4);
            shown = true;
            top = 0;
        }
    }

    void RefreshPet(object sender, EventArgs args)
    {
        Sample s = latest;
        long now = clock.ElapsedMilliseconds;
        if (now >= nextHostCheck)
        {
            nextHostCheck = now + 250;
            if (host.HasExited)
            {
                Application.ExitThread();
                return;
            }
        }

        bool fresh = now - s.when < 2300;
        bool active = fresh && s.count > 0 && !s.rect.IsEmpty && PetWindow.Available(s.owner);
        string tip = "GPT 智能伙伴 · " + (active ? "敲代码中  " + s.count + " 个会话" : s.owner == IntPtr.Zero ? "等待伙伴窗口" : !fresh ? "等待任务状态" : s.count > 0 ? "等待匹配的伙伴" : "待机");
        if (tray.Text != tip)
            tray.Text = tip;
        if (!active)
        {
            if (shown)
            {
                ShowWindow(Handle, 0);
                shown = false;
                frame = -1;
            }

            return;
        }

        if (!shown)
            start = now;
        int index = Math.Min(5, (int)((now - start) % 820) / 120);
        if (index != frame || prev != s.rect)
            Render(s.rect, index);
        if (shown && now >= top)
        {
            SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
            top = now + 950;
        }
    }

    public FocusPet(Process codex)
    {
        host = codex;
        Text = "GPT Focus Pet";
        ShowInTaskbar = false;
        FormBorderStyle = FormBorderStyle.None;
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Typing.png"))
        using (var img = new Bitmap(stream))
            strip = new Bitmap(img);
        using (var small = Art.Render(strip, 0, 32, 32))
        {
            IntPtr ptr = small.GetHicon();
            trayIcon = (Icon)Icon.FromHandle(ptr).Clone();
            DestroyIcon(ptr);
        }

        tray.Icon = trayIcon;
        tray.Text = "GPT 智能伙伴";
        var menu = new ContextMenuStrip();
        var label = menu.Items.Add("GPT · 自动敲代码");
        label.Enabled = false;
        menu.Items.Add("退出本次运行", null, delegate
        {
            Application.ExitThread();
        });
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
        var hwnd = Handle;
        tick.Interval = 30;
        tick.Tick += RefreshPet;
        tick.Start();
        var worker = new Thread(Watch);
        worker.IsBackground = true;
        worker.SetApartmentState(ApartmentState.MTA);
        worker.Start();
    }

    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr h);
    protected override void Dispose(bool disposing)
    {
        if (disposing && !stopping)
        {
            stopping = true;
            tick.Dispose();
            tray.Visible = false;
            tray.Dispose();
            trayIcon.Dispose();
            ClearFrames();
            strip.Dispose();
        }

        base.Dispose(disposing);
    }

    internal static void RunWithHost(Process codex)
    {
        if (codex == null || codex.HasExited)
            return;
        using (var single = new Mutex(false, @"Local\GPT-Dragon-FocusPet-v2-" + codex.Id))
        {
            try
            {
                if (!single.WaitOne(0))
                    return;
            }
            catch (AbandonedMutexException)
            {
            }

            try
            {
                PetWindow.SetProcessDpiAwarenessContext(new IntPtr(-4));
                Application.EnableVisualStyles();
                using (var pet = new FocusPet(codex))
                {
                    Application.Run();
                }
            }
            finally
            {
                single.ReleaseMutex();
            }
        }
    }

    [STAThread]
    static void Main(string[] args)
    {
        using (var codex = CodexHost.Find(args))
        {
            if (codex == null)
                return;
            PetWindow.HostPid = codex.Id;
            RunWithHost(codex);
        }
    }
}
