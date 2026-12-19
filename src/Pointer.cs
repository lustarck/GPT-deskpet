using System;
using System.Drawing;

// One visible pose. The native window still receives clicks and owns actual drags.
// Keep the temporary idle renderer around the pet, including the gap between passes.
sealed class Pointer {
    public const int Rest=31, Jump=35, Look=39;
    public const int JumpMs=540;
    public const int HoverMs=1500;
    Point last, anchor, press;
    Rectangle area;
    long holdUntil, overSince, steadySince, lastTime, pressedAt, jumping=-1, nextClick, nextGaze;
    int gaze=Rest;
    bool pressed, downBefore, over, curious;
    public bool Jumping { get { return jumping>=0; } }
    public bool Curious { get { return curious; } }
    public bool Near { get { return area.Width>0 && lastTime<holdUntil; } }

    public void Reset(){
        area=Rectangle.Empty;over=curious=pressed=downBefore=false;
        holdUntil=nextClick=nextGaze=0;jumping=-1;gaze=Rest;
    }
    static int Distance(Point a, Point b){return Math.Max(Math.Abs(a.X-b.X),Math.Abs(a.Y-b.Y));}
    static int Idle(long now){
        int t=(int)(now%4150);
        return t<130?Rest+1:t<330?Rest+2:t<760?Rest+3:Rest;
    }
    public int Step(long now,Point p,Rectangle box,bool down,bool blocked,bool idle,bool target){
        if(blocked || box.IsEmpty){Reset();downBefore=down;return -1;}
        bool fresh=area!=box;
        if(fresh){
            Reset();area=box;last=anchor=p;steadySince=lastTime=now;
        }
        int w=box.Width,h=box.Height;
        int dx=p.X-box.Left-w/2,dy=p.Y-box.Top-h/2;
        bool inside=box.Contains(p);
        // Cover a native hover from the first approach, even if the next sample
        // crosses the entire pet. Hold through rapid exits and direction reversals.
        bool approach=Math.Abs(dx)<w*2 && Math.Abs(dy)<h*3/2;
        if(approach)holdUntil=Math.Max(holdUntil,now+330);
        int distance=Distance(p,last);
        bool fast=!fresh && distance*1000L>Math.Max(1,now-lastTime)*w*4;
        if(!fresh && !approach && distance>w && Math.Abs(last.Y-box.Top-h/2)<h &&
            Math.Abs(dy)<h && (last.X<box.Left && p.X>=box.Right || last.X>=box.Right && p.X<box.Left))
            holdUntil=now+330;
        last=p;lastTime=now;

        if(!idle){
            pressed=over=curious=false;downBefore=down;jumping=-1;gaze=Rest;
            return -1;
        }
        if(down && !downBefore){
            pressed=inside && target && now>=nextClick && !Jumping;
            pressedAt=now;press=p;
        }
        if(pressed && (!inside || Distance(press,p)>=3 || now-pressedAt>350))pressed=false;
        if(!down && downBefore && pressed){
            if(now>pressedAt){
                jumping=now;nextClick=now+900;
                holdUntil=now+JumpMs+260;
            }
            pressed=false;
        }
        downBefore=down;
        if(Jumping){
            long dt=now-jumping;
            over=curious=false;gaze=Rest;
            if(dt<JumpMs)return Jump+(dt<95?0:dt<255?1:dt<385?2:3);
            jumping=-1;holdUntil=now+300;
        }
        if(!Near){over=curious=false;gaze=Rest;return -1;}
        if(!inside || down || fast){
            over=curious=false;
            gaze=Rest;
            return Idle(now);
        }
        if(!over){
            over=true;steadySince=overSince=now;anchor=p;nextGaze=now+80;
        }
        if(Distance(p,anchor)>Math.Max(4,w/12)){
            steadySince=now;anchor=p;
        }
        long elapsed=now-steadySince-HoverMs;
        if(elapsed>=0){
            // Lead into the upward look from either side, then relax once.
            curious=elapsed<1110;
            if(elapsed>=1110)return Idle(now);
            if(elapsed>=950)return Rest;
            if(elapsed>=850)return Rest+1;
            if(elapsed<145 || elapsed>=710)return Look+(dx<0?15:1);
            return Look;
        }
        curious=false;
        if(now>=nextGaze && now-overSince>=80){
            // A few directions only: the full circular gaze changes too abruptly
            // when the pointer crosses the centre of the face.
            int side=Math.Abs(dx)<w/9?0:Math.Sign(dx);
            if(side==0)gaze=Rest;
            else{
                int tilt=dy< -h/8?2:dy>h/10?5:4;
                gaze=Look+(side>0?tilt:16-tilt);
            }
            nextGaze=now+125;
        }
        return gaze==Rest ? Idle(now) : gaze;
    }
}
