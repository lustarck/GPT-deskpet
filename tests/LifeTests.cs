using System;
using System.Drawing;
using System.Collections.Generic;
class LifeTests {
    static void Assert(bool value,string error){if(!value)throw new Exception(error);}
    static void Main(){
        var h=new HeadStroke();
        var box=new Rectangle(100,100,113,122);
        int strokes=0;
        int[] path={138,156,174,150,138,152,166};
        for(int i=0;i<path.Length;i++)if(h.Step(i*50,new Point(path[i],135),box,true))strokes++;
        Assert(strokes==1,"one pet");
        for(int i=0;i<350;i++)Assert(!h.Step(1000+i*40,new Point(path[i%7],i<160?170:135),box,i<160),"outside head or button held");
        var s=new Life(17);
        Assert(s.Step(0,-1,false,false,true)==28,"pet start");
        Assert(s.Step(280,-1,false,false,false)==29,"pet tilt");
        Assert(s.Step(400,-1,false,true,true)==-1,"drag during pet");
        Assert(s.Step(500,500,true,false,true)==6,"drag grooming");
        Assert(s.Step(2139,500,true,false,true)==14,"finish grooming");
        Assert(s.Step(2140,500,true,false,false)==15,"desk");
        Assert(s.Step(2720,500,true,false,false)==0,"work");
        Assert(s.Step(2800,500,true,false,true)==20 && s.Step(3100,500,true,false,false)==22,"seated pet");
        Assert(s.Step(3120,500,false,false,false)==22 && s.Step(3260,500,true,false,false)==22,"brief gap");
        s.Step(3790,500,false,false,false);
        Assert(s.Step(4010,500,false,false,false)==23,"close");
        Assert(s.Step(4300,500,false,false,false)==24,"closed");
        Assert(s.Step(4340,500,true,false,false)==17,"reopen without duplicate desk");
        for(int restart=0;restart<1800;restart+=10){
            var life=new Life(restart);
            for(int t=0;t<4800;t+=10){
                bool on=t<1000 || t>=1000+restart;
                int frame=life.Step(t,-1,on,false,false);
                Assert(frame<31 && frame>=-1,"frame index");
                if(on)Assert(frame>=0 && frame!=23 && frame!=24 && frame!=25 && frame!=26 && frame!=27 && frame!=28,"delayed close");
                if(t>3500)Assert(frame<6 && frame>=0,"resume typing");
            }
        }
        var seen=new HashSet<int>();
        s.Reset();
        for(int t=0;t<480000;t+=20){
            int f=s.Step(t,-1,true,false,false);
            if(t>600)Assert((f>=0 && f<6) || (f>=19 && f<=21),"lost desk");
            seen.Add(f);
        }
        Assert(seen.Contains(19)&&seen.Contains(20)&&seen.Contains(21),"variation");
        Console.WriteLine("PASS strokes, interrupted pat, 180 restart timings, 8 minutes simulated work and all variations");
    }
}
