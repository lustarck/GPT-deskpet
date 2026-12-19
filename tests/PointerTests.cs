using System;
using System.Drawing;
class PointerTests {
    static void Check(bool condition, string s){if(!condition)throw new Exception(s);}
    static void Main(){
        foreach(var width in new[]{64,113,192,320}){
            var b=new Rectangle(-423,100,width,width*208/192);
            var c=new Point(b.Left+width/2,b.Top+b.Height/4);
            var q=new Pointer();
            var h=new HeadStroke();
            for(int t=0;t<5000;t+=10){
                var p=new Point(c.X+(int)(1.35*width*Math.Sin(t/60.0)),c.Y);
                int i=q.Step(t,p,b,false,false,true,true);
                Check(i>=Pointer.Rest && i<Pointer.Jump && !q.Jumping && !q.Curious,"fast pass");
                Check(!h.Step(t,p,b,true),"large sweep misread as stroke");
            }
            q.Reset();
            var l=new Point(c.X-width/6,c.Y);
            Check(q.Step(0,l,b,false,false,true,true)<Pointer.Jump,"instant enter");
            Check(q.Step(100,l,b,false,false,true,true)>Pointer.Look,"left glance");
            q.Step(500,l,b,false,false,true,true);
            Check(!q.Curious,"old hover threshold");
            q.Step(1499,l,b,false,false,true,true);
            Check(!q.Curious,"early hover");
            q.Step(1500,l,b,false,false,true,true);
            Check(q.Curious,"hover");
            q.Step(1750,l,b,false,false,true,true);
            Check(q.Curious,"hold tilt");
            q.Step(2610,l,b,false,false,true,true);
            Check(!q.Curious,"no hover replay");
            q.Reset();
            q.Step(2400,l,b,true,false,true,true);
            Check(q.Step(2480,l,b,false,false,true,true)==Pointer.Jump,"start on release");
            var far=new Point(b.Left-500,b.Top);
            Check(q.Step(2600,far,b,false,false,true,false)==Pointer.Jump+1,"leave mid-jump");
            Check(q.Step(2760,l,b,true,false,true,true)==Pointer.Jump+2,"double click");
            Check(q.Step(2890,l,b,false,false,true,true)==Pointer.Jump+3,"no restart");
            q.Step(3050,l,b,false,false,true,true);
            Check(!q.Jumping,"jump completion");
            q.Step(3500,l,b,true,false,true,false);
            q.Step(3560,l,b,false,false,true,true);
            Check(!q.Jumping,"click through");
            q.Step(3700,l,b,true,false,true,true);
            Check(q.Step(3760,c,b,true,true,true,true)==-1,"drag");
            Check(q.Step(3980,c,b,false,true,true,true)==-1,"landing");
            q.Step(4140,c,b,false,false,true,true);
            Check(!q.Jumping,"no jump on drop");
            q.Step(4500,c,b,true,false,true,true);
            q.Step(4990,c,b,false,false,true,true);
            Check(!q.Jumping,"long press");
            Check(q.Step(5120,c,b,false,false,false,true)==-1,"work priority");
            q.Reset();
            q.Step(6000,c,b,false,false,true,true);
            Check(q.Step(6100,far,b,false,false,true,true)>=Pointer.Rest,"grace");
            Check(q.Step(6400,far,b,false,false,true,true)==-1,"native handoff");
        }
        Console.WriteLine("PASS 4 scales, sweeping, glance, dwell, click, drag, cooldown, task priority and exit");
    }
}
