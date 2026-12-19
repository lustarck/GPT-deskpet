using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Linq;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Automation;

static class PetSettings
{
    internal static readonly string OverrideName = ReadName(AppDomain.CurrentDomain.BaseDirectory);
    internal static readonly string Name = OverrideName ?? PetProfile.Name;

    internal static string ReadName(string directory)
    {
        try
        {
            var path = Path.Combine(directory, "pet-name.txt");
            if (!File.Exists(path) || new FileInfo(path).Length > 1024) return null;
            var name = File.ReadAllText(path, Encoding.UTF8).Trim();
            return name.Length > 0 && name.Length <= 64 && !name.Any(Char.IsControl) ? name : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }
}

static class Activity
{
    [DllImport("winsqlite3.dll")]
    static extern int sqlite3_open_v2(byte[] name, out IntPtr db, int flags, IntPtr vfs);
    [DllImport("winsqlite3.dll")]
    static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int len, out IntPtr stmt, IntPtr tail);
    [DllImport("winsqlite3.dll")]
    static extern int sqlite3_step(IntPtr stmt);
    [DllImport("winsqlite3.dll")]
    static extern int sqlite3_column_int(IntPtr stmt, int col);
    [DllImport("winsqlite3.dll")]
    static extern int sqlite3_finalize(IntPtr stmt);
    [DllImport("winsqlite3.dll")]
    static extern int sqlite3_close(IntPtr db);
    [DllImport("kernel32.dll")]
    internal static extern ulong GetTickCount64();
    static byte[] Utf(string s)
    {
        return Encoding.UTF8.GetBytes(s + "\0");
    }

    public static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex");
    public static string Db()
    {
        return Directory.EnumerateFiles(Root, "thread_history_*.sqlite").Where(s => Regex.IsMatch(Path.GetFileName(s), @"^thread_history_\d+\.sqlite$")).OrderByDescending(s => File.GetLastWriteTimeUtc(s)).First();
    }

    public static int Count(string file)
    {
        // Read only lifecycle fields. An unfinished older turn must not mask a later completion.
        var boot = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds - (long)(GetTickCount64() / 1000) - 5;
        string sql = @"SELECT COUNT(*) FROM thread_turns AS t
           WHERE t.status='inProgress' AND t.completed_at IS NULL AND t.started_at >= " + boot + @" AND NOT EXISTS(SELECT 1 FROM thread_turns AS later
              WHERE later.thread_id=t.thread_id AND later.rollout_ordinal>t.rollout_ordinal)";
        IntPtr db = IntPtr.Zero, stmt = IntPtr.Zero;
        try
        {
            if (sqlite3_open_v2(Utf(file), out db, 1, IntPtr.Zero) != 0)
                return -1;
            if (sqlite3_prepare_v2(db, Utf(sql), -1, out stmt, IntPtr.Zero) != 0)
                return -1;
            return sqlite3_step(stmt) == 100 ? sqlite3_column_int(stmt, 0) : -1;
        }
        finally
        {
            if (stmt != IntPtr.Zero)
                sqlite3_finalize(stmt);
            if (db != IntPtr.Zero)
                sqlite3_close(db);
        }
    }

    public static bool Selected()
    {
        // A user-supplied display name also supports other installed pets.
        bool desktop = false, match = PetProfile.MatchByName || PetSettings.OverrideName != null;
        foreach (string row in File.ReadLines(Path.Combine(Root, "config.toml")))
        {
            string s = row.Trim();
            if (s.StartsWith("["))
            {
                if (desktop)
                    break;
                desktop = s == "[desktop]";
            }

            if (!desktop)
                continue;
            if (Regex.IsMatch(s, @"^avatar-overlay-pet-visible\s*=\s*false\b"))
                return false;
            if (Regex.IsMatch(s, "^selected-avatar-id\\s*=\\s*['\"]custom:gpt-dragon['\"]"))
                match = true;
        }

        return match;
    }
}

static class PetWindow
{
    internal static int HostPid = 0;
    delegate bool EnumProc(IntPtr h, IntPtr p);
    [DllImport("user32.dll")]
    static extern bool EnumWindows(EnumProc f, IntPtr p);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")]
    static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")]
    static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassName(IntPtr h, StringBuilder b, int max);
    [DllImport("user32.dll")]
    internal static extern bool SetProcessDpiAwarenessContext(IntPtr c);
    [DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int v, int n);
    internal static bool Available(IntPtr h)
    {
        int v;
        return h != IntPtr.Zero && IsWindowVisible(h) && !IsIconic(h) && (DwmGetWindowAttribute(h, 14, out v, 4) != 0 || v == 0);
    }

    internal static bool Suitable(IntPtr h)
    {
        if ((GetWindowLong(h, -20) & 0x88) != 0x88 || !Available(h))
            return false;
        var name = new StringBuilder(80);
        GetClassName(h, name, 80);
        if (name.ToString() != "Chrome_WidgetWin_1")
            return false;
        int pid;
        GetWindowThreadProcessId(h, out pid);
        return HostPid != 0 && pid == HostPid;
    }

    internal static IntPtr Find()
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows(delegate (IntPtr h, IntPtr unused)
        {
            try
            {
                if (Suitable(h))
                {
                    found = h;
                    return false;
                }
            }
            catch
            {
            }

            return true;
        }, IntPtr.Zero);
        return found;
    }

    static readonly PropertyCondition Images = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Image);
    static AutomationElement last;
    static IntPtr owner;
    static Rectangle Bounds(AutomationElement img)
    {
        if (img == null || img.Current.IsOffscreen)
            return Rectangle.Empty;
        string name = img.Current.Name;
        if (!String.Equals(name, PetSettings.Name, StringComparison.OrdinalIgnoreCase) && !name.StartsWith(PetSettings.Name + " ", StringComparison.OrdinalIgnoreCase))
            return Rectangle.Empty;
        var r = img.Current.BoundingRectangle;
        if (r.IsEmpty || r.Width < 50 || r.Width > 960 || Math.Abs(r.Height / r.Width - 208.0 / 192) > .055)
            return Rectangle.Empty;
        return new Rectangle((int)Math.Floor(r.X), (int)Math.Floor(r.Y), (int)Math.Round(r.Width), (int)Math.Round(r.Height));
    }

    internal static Rectangle Locate(IntPtr h)
    {
        if (h == IntPtr.Zero)
            return Rectangle.Empty;
        if (last != null && owner == h)
        {
            try
            {
                var box = Bounds(last);
                if (!box.IsEmpty)
                    return box;
            }
            catch
            {
            }
        }

        last = null;
        var overlay = AutomationElement.FromHandle(h);
        foreach (AutomationElement img in overlay.FindAll(TreeScope.Descendants, Images))
        {
            var box = Bounds(img);
            if (!box.IsEmpty)
            {
                last = img;
                owner = h;
                return box;
            }
        }

        return Rectangle.Empty;
    }
}
