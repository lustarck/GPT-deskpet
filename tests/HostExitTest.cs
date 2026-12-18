using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

class HostExitTest
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--fake-app")
        {
            Thread.Sleep(1900);
            return 0;
        }

        if (CodexHost.Find(new[] { "--codex", Process.GetCurrentProcess().Id.ToString() }) != null)
            throw new Exception("An unrelated process should not be accepted");
        if (CodexHost.Find(new[] { "--codex", "0" }) != null)
            throw new Exception("An invalid PID should not be accepted");
        using (var host = Process.Start(new ProcessStartInfo { FileName = Application.ExecutablePath, Arguments = "--fake-app", UseShellExecute = false, CreateNoWindow = true }))
        {
            var elapsed = Stopwatch.StartNew();
            var watchdog = new System.Windows.Forms.Timer
            {
                Interval = 6000
            };
            bool expired = false;
            watchdog.Tick += delegate
            {
                expired = true;
                Application.ExitThread();
            };
            watchdog.Start();
            FocusPet.RunWithHost(host);
            watchdog.Stop();
            if (expired || !host.HasExited || elapsed.ElapsedMilliseconds < 1500)
                throw new Exception("Incorrect lifetime");
            Console.WriteLine("PASS exited after host. Elapsed {0}ms; delay {1}ms; forms remaining {2}", elapsed.ElapsedMilliseconds, (int)(DateTime.Now - host.ExitTime).TotalMilliseconds, Application.OpenForms.Count);
            return Application.OpenForms.Count;
        }
    }
}
