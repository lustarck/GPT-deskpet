using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Diagnostics.Eventing.Reader;
using System.Threading;

static class CodexHost
{
    // This is the AUMID in the scheduled task, independent of MSIX version and image path.
    internal const string AppId = "OpenAI.Codex_2p2nqsd0c76g0!App";
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int GetApplicationUserModelId(IntPtr process, ref uint count, StringBuilder id);
    internal static bool Matches(string appId, int session, int currentSession)
    {
        return session == currentSession && String.Equals(AppId, appId, StringComparison.Ordinal);
    }

    static Process OpenHost(int pid, int session, int attempts)
    {
        // Keeping the validated process handle pins this lifetime even if Windows reuses its PID.
        for (int i = 0; i < attempts; i++)
        {
            Process p = null;
            bool accepted = false;
            try
            {
                p = Process.GetProcessById(pid);
                if (p.SessionId != session || p.HasExited)
                    return null;
                var id = new StringBuilder(512);
                uint size = (uint)id.Capacity;
                if (GetApplicationUserModelId(p.Handle, ref size, id) == 0)
                {
                    if (!Matches(id.ToString(), p.SessionId, session) || p.HasExited)
                        return null;
                    accepted = true;
                    return p;
                }
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
            catch (System.ComponentModel.Win32Exception)
            {
            }
            finally
            {
                if (!accepted && p != null)
                    p.Dispose();
            }

            if (i + 1 < attempts)
                Thread.Sleep(100);
        }

        return null;
    }

    // A manual invocation has no PID. Read only activation records for this app.
    static Process LastActivation(int session)
    {
        const string log = "Microsoft-Windows-AppModel-Runtime/Admin";
        const string filter = "*[System[Provider[@Name='Microsoft-Windows-AppModel-Runtime'] and EventID=201] and EventData[Data[@Name='ApplicationName']='" + AppId + "']]";
        try
        {
            var query = new EventLogQuery(log, PathType.LogName, filter)
            {
                ReverseDirection = true
            };
            using (var reader = new EventLogReader(query))
            using (var selector = new EventLogPropertySelector(new[] { "Event/EventData/Data[@Name='ProcessID']" }))
            {
                for (int n = 0; n < 16; n++)
                {
                    using (var ev = reader.ReadEvent() as EventLogRecord)
                    {
                        if (ev == null)
                            break;
                        int pid;
                        if (!Int32.TryParse(Convert.ToString(ev.GetPropertyValues(selector)[0]), out pid) || pid <= 0)
                            continue;
                        var p = OpenHost(pid, session, 1);
                        if (p == null)
                            continue;
                        try
                        {
                            if (ev.TimeCreated.HasValue && Math.Abs((p.StartTime - ev.TimeCreated.Value).TotalSeconds) < 30)
                                return p;
                        }
                        catch (InvalidOperationException)
                        {
                        }
                        catch (System.ComponentModel.Win32Exception)
                        {
                        }

                        p.Dispose();
                    }
                }
            }
        }
        catch (EventLogException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (System.Security.SecurityException)
        {
        }

        return null;
    }

    internal static Process Find(string[] args)
    {
        int session;
        using (var self = Process.GetCurrentProcess())
            session = self.SessionId;
        if (args.Length > 2 || (args.Length > 0 && args[0] != "--codex"))
            return null;
        if (args.Length < 2 || args[1] == "$(CodexPid)" || String.IsNullOrEmpty(args[1]))
            return LastActivation(session);
        int pid;
        if (!Int32.TryParse(args[1], out pid) || pid <= 0)
            return null;
        return OpenHost(pid, session, 20);
    }
}
