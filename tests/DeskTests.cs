using System;
using System.Drawing;

static class DeskTests {
    static void Check(bool ok, string what){if(!ok)throw new Exception(what);}
    static void Main(){
        var b=new Rectangle(600,350,113,122);
        var center=new Point(655,384);
        var q=new Pointer();
        var g=new DragGate();
        var life=new Life(23);
        bool sawPat=false;

        for(int ms=0; ms<90000; ms+=10){
            int cycle=ms%10000;
            var p=center;
            if(cycle>=2000 && cycle<3000)p.X+= (int)(120*Math.Sin(ms/55.0));
            if(cycle>=4000 && cycle<4700)p.X+=(cycle-4000)/5;
            if(cycle>=5100 && cycle<5300)p.X+=(cycle-5100)/43;
            var rect=b;
            if(cycle>=6000 && cycle<6100)rect.Offset(1,-1);
            if(cycle>=7000 && cycle<7350)rect.Offset(-32,9);
            bool down=(cycle>=3500 && cycle<3570) || (cycle>=4000 && cycle<4700) ||
                      (cycle>=5100 && cycle<5300);
            bool hit=cycle<4000 || cycle>=4700;
            bool hidden=g.Step(ms,down,p,rect,ms-1,true,life.AtDesk,hit);
            int pose=life.Step(ms,g.ResumedAt,true,hidden,cycle==8000);
            int pointer=q.Step(ms,p,rect,down,hidden,false,hit);
            if(ms>800){
                Check(!hidden && !g.Held && g.ResumedAt<0,"false drag at "+ms);
                Check(pointer<0 && !q.Jumping && !q.Curious,"pointer leaked at "+ms);
                Check((pose>=0 && pose<=5) || (pose>=19 && pose<=22),"standing pose "+pose);
                if(pose==22)sawPat=true;
            }
        }
        Check(sawPat,"no seated response");
        Check(life.Step(90000,-1,true,true,false)==-1,"hide for lost bounds");
        Check(Life.Seated(life.Step(90050,-1,true,false,false)),"no second opening on return");
        Check(!g.Step(90100,true,center,b,90099,true,true,true),"down");
        var p2=new Point(center.X+22,center.Y);
        Check(g.Step(90120,true,p2,b,90119,true,true,true) && g.Held,"intentional drag");
        b.Offset(22,0);
        g.Step(90150,true,p2,b,90149,true,true,true);
        g.Step(90190,false,p2,b,90189,true,true,false);
        for(int t=90200;t<=90320;t+=20)g.Step(t,false,p2,b,t-1,true,true,false);
        var at=g.ResumedAt;
        Check(at>=90200 && life.Step(at,at,true,false,false)==6,"groom on actual drop");
        Check(life.Step(at+Motion.TidyMs,at,true,false,false)==15,"desk after grooming");
        Check(life.Step(at+Motion.TidyMs+Motion.SitMs,at,true,false,false)==0,"work resumes");
        q.Reset();
        q.Step(0,p2,b,false,false,true,true);
        q.Step(1400,p2,b,false,false,true,true);
        p2.X+=15;
        q.Step(1450,p2,b,false,false,true,true);
        q.Step(2949,p2,b,false,false,true,true);
        Check(!q.Curious,"must restart dwell timer after movement");
        q.Step(2950,p2,b,false,false,true,true);
        Check(q.Curious,"1500 ms after movement");
        q.Step(2960,p2,b,false,false,false,true);
        Check(!q.Curious,"clear on work");
        Console.WriteLine("PASS 9000 work ticks, seated pat, layout changes, click jitter, true drag, 1500ms dwell reset");
    }
}
