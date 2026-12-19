using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading;

[assembly: AssemblyVersion("1.1.0.0")]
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
    [DllImport("user32.dll")]
    static extern bool GetCursorPos(out Point p);
    [DllImport("user32.dll")]
    static extern int GetSystemMetrics(int index);
    readonly DragGate gesture = new DragGate();
    readonly NativeMask mask = new NativeMask();
    readonly AutoResetEvent readNow = new AutoResetEvent(false);
    volatile bool settling, held, armed, tidying;
    int refreshCount;
    bool wasWorking;
    long checkedAt = -1;
    IntPtr owner;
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

    readonly Bitmap strip, groom;
    readonly IntPtr[] bitmaps = new IntPtr[Motion.TotalImages];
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
        public bool selected;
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
        bool selected = false;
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
                    long began = clock.ElapsedMilliseconds;
                    if (Interlocked.Exchange(ref refreshCount, 0) != 0 || began >= next)
                    {
                        selected = Activity.Selected();
                        if (!selected)
                            count = 0;
                        else
                        {
                            try
                            {
                                if (file == null || !File.Exists(file))
                                    file = Activity.Db();
                                int reading = Activity.Count(file);
                                if (reading >= 0)
                                    count = reading;
                                else
                                    file = null;
                            }
                            catch (InvalidOperationException)
                            {
                                file = null;
                                count = 0;
                            }
                        }

                        next = clock.ElapsedMilliseconds + 350;
                    }

                    var bounds = selected ? PetWindow.Locate(h) : Rectangle.Empty;
                    latest = new Sample
                    {
                        owner = h,
                        rect = bounds,
                        count = count,
                        selected = selected,
                        when = began
                    };
                    if (selected)
                        wait = settling ? 16 : armed ? 22 : held ? 40 : tidying ? 45 : count > 0 ? 120 : 230;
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

            readNow.WaitOne(wait);
        }
    }

    void ClearFrames()
    {
        for (int i = 0; i < bitmaps.Length; i++)
        {
            if (bitmaps[i] != IntPtr.Zero)
                DeleteObject(bitmaps[i]);
            bitmaps[i] = IntPtr.Zero;
        }

        cached = Size.Empty;
    }

    void Prepare(Rectangle r)
    {
        if (cached != r.Size)
        {
            ClearFrames();
            for (int i = 0; i < bitmaps.Length; i++)
            {
                using (var im = Art.Render(strip, i, r.Width, r.Height, groom))
                {
                    mask.Include(im, i == 0);
                    bitmaps[i] = im.GetHbitmap(Color.FromArgb(0));
                }
            }

            cached = r.Size;
        }
    }

    void ClearOverlay()
    {
        if (shown)
        {
            ShowWindow(Handle, 0);
            shown = false;
            frame = -1;
        }

        mask.Restore();
    }

    void Render(Rectangle r, int index)
    {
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
            {
                ClearOverlay();
                return;
            }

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

        if (s.owner != owner)
        {
            ClearOverlay();
            gesture.Reset();
            owner = s.owner;
        }

        bool fresh = now - s.when < 850;
        bool hasWork = fresh && s.count > 0;
        bool selected = fresh && s.selected && PetWindow.Available(s.owner);
        bool down = selected && (GetAsyncKeyState(GetSystemMetrics(23) != 0 ? 2 : 1) & 0x8000) != 0;
        Point cursor = Point.Empty;
        if (down && !GetCursorPos(out cursor))
            down = false;
        bool hide = gesture.Step(now, down, cursor, s.rect, s.when, selected);
        long resume = gesture.ResumedAt;
        long elapsed = now - resume;
        tidying = resume >= 0 && elapsed < Motion.TidyMs && !hide;
        if (gesture.Settling != settling || gesture.Held != held || gesture.Armed != armed)
        {
            settling = gesture.Settling;
            held = gesture.Held;
            armed = gesture.Armed;
            if (settling)
                Interlocked.Exchange(ref refreshCount, 1);
            readNow.Set();
        }

        if (tidying && elapsed >= Motion.TidyMs - 90 && checkedAt != resume)
        {
            checkedAt = resume;
            Interlocked.Exchange(ref refreshCount, 1);
            readNow.Set();
        }

        int interval = selected && (hasWork || hide || down || tidying) ? 10 : 25;
        if (tick.Interval != interval)
            tick.Interval = interval;
        if (hasWork && !wasWorking)
            start = now;
        wasWorking = hasWork;
        int index = Motion.Frame(now, resume, start, hasWork, hide || !selected || s.rect.IsEmpty);
        bool active = index >= 0;
        string tip = "GPT 智能伙伴 · " + (held ? "拎起中" : tidying ? "整理仪容" : active ? "敲代码中  " + s.count + " 个会话" : s.owner == IntPtr.Zero ? "等待伙伴窗口" : !fresh ? "等待任务状态" : s.count > 0 ? "等待 GPT 本地版" : "待机");
        if (tray.Text != tip)
            tray.Text = tip;
        if (!active)
        {
            ClearOverlay();
            return;
        }

        Prepare(s.rect);
        if (!mask.Ensure(owner, s.rect, now))
        {
            ClearOverlay();
            return;
        }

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
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Groom.png"))
        using (var img = new Bitmap(stream))
            groom = new Bitmap(img);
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
            readNow.Set();
            tick.Dispose();
            tray.Visible = false;
            tray.Dispose();
            trayIcon.Dispose();
            mask.Dispose();
            ClearFrames();
            strip.Dispose();
            groom.Dispose();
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
