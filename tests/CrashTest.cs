using System;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
static class CodexHost {
    public static Process Find(string[] args){return Process.GetProcessById(int.Parse(args[1]));}
}
static class PetWindow {
    public static int HostPid;
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    public static bool Suitable(IntPtr h){
        int pid;
        return GetWindowThreadProcessId(h,out pid)!=0 && pid==HostPid;
    }
    public static void SetProcessDpiAwarenessContext(IntPtr v){}
}
class CrashTest {
    [DllImport("user32.dll")] static extern int GetWindowRgn(IntPtr h,IntPtr r);
    [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h,IntPtr r,bool redraw);
    [DllImport("gdi32.dll")] static extern IntPtr CreateRectRgn(int a,int b,int c,int d);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    static int Region(IntPtr h){
        IntPtr r=CreateRectRgn(0,0,0,0);
        try{return GetWindowRgn(h,r);}finally{DeleteObject(r);}
    }
    [STAThread] static int Main(string[] args){
        if(args.Length>0 && args[0]=="--restore-mask"){Recovery.Watch(args);return 0;}
        if(args.Length>0){
            PetWindow.HostPid=int.Parse(args[0]);
            var mask=new NativeMask{Guard=new Recovery()};
            if(!mask.Guard.Start(PetWindow.HostPid,0))return 5;
            using(var bmp=new Bitmap(113,122)){
                using(var g=Graphics.FromImage(bmp))g.FillEllipse(Brushes.Black,12,10,90,98);
                mask.Include(bmp,true);
            }
            var h=new IntPtr(long.Parse(args[1]));
            if(!mask.Ensure(h,new Rectangle(-27980,-27980,113,122),0))return 6;
            Thread.Sleep(500);
            Environment.Exit(78); // No cleanup or finalizers in this disposable test process.
        }
        for(int replace=0;replace<=1;replace++)
        using(var f=new Form{FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,
            StartPosition=FormStartPosition.Manual,Bounds=new Rectangle(-28000,-28000,230,230)}){
            var h=f.Handle;
            using(var child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,Process.GetCurrentProcess().Id+" "+h.ToInt64()){
                CreateNoWindow=true,UseShellExecute=false})){
                var sw=Stopwatch.StartNew();
                bool clipped=false;
                while(sw.ElapsedMilliseconds<7500){
                    Application.DoEvents();
                    if(!clipped && Region(h)==3){
                        clipped=true;
                        if(replace==1)SetWindowRgn(h,CreateRectRgn(0,0,180,180),true);
                    }
                    if(child.HasExited && (!clipped || (replace==0 && Region(h)==0) || (replace==1 && (DateTime.Now-child.ExitTime).TotalMilliseconds>500)))break;
                    Thread.Sleep(10);
                }
                Console.WriteLine("crash exit={0} masked={1} expected={2} actual={3} time={4}",child.ExitCode,clipped,replace*2,Region(h),sw.ElapsedMilliseconds);
                if(child.ExitCode!=78 || !clipped || Region(h)!=replace*2)return 1;
            }
        }
        return 0;
    }
}
