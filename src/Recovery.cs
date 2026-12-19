using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// Child mode has no UI. A private inherited pipe closes even on an unhandled crash.
// Remember the last two regions to cover death during a mask replacement.
sealed class Recovery : IDisposable {
    [DllImport("gdi32.dll")] static extern uint GetRegionData(IntPtr region,uint size,byte[] data);
    [DllImport("gdi32.dll")] static extern IntPtr CreateRectRgn(int a,int b,int c,int d);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowRgn(IntPtr hwnd,IntPtr region);
    [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr hwnd,IntPtr region,bool redraw);

    Process child;
    long nextAttempt;
    public bool Running {get {return child!=null && !child.HasExited;}}
    public bool Start(int host,long now){
        if(Running)return true;
        if(now<nextAttempt)return false;
        nextAttempt=now+3000;
        Dispose();
        try{
            var info=new ProcessStartInfo(Application.ExecutablePath,"--restore-mask "+Process.GetCurrentProcess().Id+" "+host){
                CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true
            };
            child=Process.Start(info);
            var ready=child.StandardOutput.ReadLineAsync();
            if(ready.Wait(3000) && ready.Result=="ready" && Running)return true;
        }catch(Exception){}
        Dispose();return false;
    }
    static byte[] RegionBytes(IntPtr h){
        uint size=GetRegionData(h,0,null);
        if(size<32 || size>1048576)return null;
        var bytes=new byte[size];
        return GetRegionData(h,size,bytes)==size ? bytes:null;
    }
    public bool Record(IntPtr hwnd,IntPtr region){
        try{
            var data=RegionBytes(region);
            if(!Running || data==null)return false;
            child.StandardInput.WriteLine(hwnd.ToInt64()+" "+Convert.ToBase64String(data));
            child.StandardInput.Flush();
            return true;
        }catch(IOException){return false;}catch(InvalidOperationException){return false;}
    }
    public void Dispose(){
        if(child==null)return;
        try{child.StandardInput.Close();child.WaitForExit(800);}catch(Exception){}
        child.Dispose();child=null;
    }
    static void Repair(string line){
        if(String.IsNullOrEmpty(line))return;
        var pair=line.Split(' ');
        var hwnd=new IntPtr(long.Parse(pair[0]));
        if(!PetWindow.Suitable(hwnd))return;
        var data=Convert.FromBase64String(pair[1]);
        var region=CreateRectRgn(0,0,0,0);
        try{
            for(int n=0;n<3;n++){
                if(GetWindowRgn(hwnd,region)!=3)return;
                var current=RegionBytes(region);
                if(current==null || !data.SequenceEqual(current) || !PetWindow.Suitable(hwnd))return;
                if(SetWindowRgn(hwnd,IntPtr.Zero,true)!=0)return;
                Thread.Sleep(45);
            }
        }finally{DeleteObject(region);}
    }
    public static void Watch(string[] args){
        try{
            using(var parent=Process.GetProcessById(int.Parse(args[1])))
            using(var host=CodexHost.Find(new[]{"--codex",args[2]})){
                if(host==null || parent.SessionId!=host.SessionId ||
                    !String.Equals(parent.MainModule.FileName,Application.ExecutablePath,StringComparison.OrdinalIgnoreCase))return;
                PetWindow.HostPid=host.Id;
                PetWindow.SetProcessDpiAwarenessContext(new IntPtr(-4));
                string prior=null,last=null,next;
                Console.WriteLine("ready");Console.Out.Flush();
                try{
                    while((next=Console.ReadLine())!=null){prior=last;last=next;}
                }catch(IOException){}
                if(!host.HasExited){Repair(last);Repair(prior);}
            }
        }catch(Exception){}
    }
}
