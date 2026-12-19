using System;
using System.Drawing;

// A stroke needs two deliberate changes of direction. No clicks or hooks.
sealed class HeadStroke {
    int direction, turns, extreme, lo, hi, startY;
    long began, lastMove, until;
    bool inside;
    public void Reset(){ inside=false; turns=direction=0; }
    public bool Step(long now, Point p, Rectangle box, bool enabled){
        int x=p.X-box.Left, y=p.Y-box.Top;
        if(!enabled || now<until || box.IsEmpty || x<box.Width*.25 || x>box.Width*.75 ||
            y<box.Height*.12 || y>box.Height*.41){Reset();return false;}
        if(!inside || now-lastMove>390 || now-began>1350){
            Reset();inside=true;startY=y;lo=hi=extreme=x;began=lastMove=now;return false;
        }
        lo=Math.Min(lo,x);hi=Math.Max(hi,x);
        if(hi-lo>box.Width*.40 || Math.Abs(y-startY)>box.Height*.115){
            Reset();return false;
        }
        int delta=x-extreme;
        if(direction!=0 && Math.Sign(delta)==direction){
            extreme=x;lastMove=now;return false;
        }
        if(Math.Abs(delta)<Math.Max(7,box.Width/9))return false;
        if(direction!=0)turns++;
        direction=Math.Sign(delta);extreme=x;lastMove=now;
        if(turns<2 || now-began<190)return false;
        Reset();until=now+1550;return true;
    }
}

// A single pose owns the entire output at every instant.
sealed class Life {
    enum Phase { Idle, Groom, Open, Type, Close, Stroke }
    Phase phase;
    readonly Random rng;
    long since, nextVariation, variantAt, endAt=-1, lastLanding=-1;
    int variant=-1, previous=-1;
    bool workingPat;
    public Life(int seed){ rng=new Random(seed); }
    public Life():this(Environment.TickCount){}
    public bool CanPet {get{return phase==Phase.Idle || phase==Phase.Type;}}
    public bool AtDesk {get{return phase==Phase.Type;}}
    public static bool Seated(int pose){return (pose>=0 && pose<=5) || (pose>=19 && pose<=22);}
    public string Label {
        get{
            if(phase==Phase.Open)return "准备工作";
            if(phase==Phase.Close)return "收工啦";
            if(phase==Phase.Stroke || workingPat)return "摸摸头";
            return null;
        }
    }
    public void Reset(){
        phase=Phase.Idle;lastLanding=endAt=-1;variant=-1;workingPat=false;
    }
    void Enter(Phase p,long t){
        phase=p;since=t;endAt=-1;variant=-1;workingPat=false;
        if(p==Phase.Type)nextVariation=t+rng.Next(20000,60001);
    }
    public int Step(long t,long resume,bool work,bool hidden,bool stroke){
        if(hidden){
            // A window location refresh is not a new job. A genuine drop is
            // identified by a new resume timestamp and still enters Groom.
            if(work && AtDesk){variant=-1;workingPat=false;endAt=-1;}
            else Reset();
            return -1;
        }
        if(resume>=0 && resume!=lastLanding && t-resume<Motion.TidyMs){
            lastLanding=resume;
            Enter(Phase.Groom,resume);
        }
        if(phase==Phase.Groom){
            int tidy=Motion.Tidy(t-since);
            if(tidy>=0)return tidy;
            Enter(Phase.Idle,t);
        }
        if(phase==Phase.Stroke && (work || t-since>=1000))Enter(Phase.Idle,t);
        if(phase==Phase.Idle){
            if(work)Enter(Phase.Open,t);
            else if(stroke)Enter(Phase.Stroke,t);
            else return -1;
        }
        long dt=t-since;
        if(phase==Phase.Stroke)
            return dt<110?28:dt<330?29:dt<530?30:dt<720?29:dt<900?30:28;
        if(phase==Phase.Close){
            if(work){
                // If the desk is still present, reopen directly from its current pose.
                if(dt<160)Enter(Phase.Type,t);
                else Enter(Phase.Open,t-(dt<420?285:dt<570?150:0));
            }else{
                if(dt>=1510){Enter(Phase.Idle,t);return -1;}
                return dt<160?23:dt<260?18:dt<420?24:dt<570?25:dt<705?27:
                    dt<1050?26:dt<1230?27:dt<1390?28:14;
            }
        }
        if(phase==Phase.Open){
            dt=t-since;
            if(!work && dt<150){Enter(Phase.Idle,t);return -1;}
            if(dt<Motion.SitMs)
                return dt<150?15:dt<285?16:dt<420?17:18;
            Enter(Phase.Type,t);
        }
        if(!work){
            if(endAt<0)endAt=t;
            if(t-endAt>=220){Enter(Phase.Close,t);return 23;}
        }else endAt=-1;
        if(stroke && work){
            variantAt=t;variant=3;workingPat=true;
        }else if(work && t>=nextVariation && variant<0){
            variant=previous<0?rng.Next(3):(previous+1+rng.Next(2))%3;
            previous=variant;variantAt=t;nextVariation=t+rng.Next(20000,60001);
        }
        long v=t-variantAt;
        if(variant>=0){
            if(variant==0 && v<1100)return v<430?19:v<610?20:19;
            if(variant==1 && v<880)return v<350?21:(int)(v/82)%6;
            if(variant==2 && v<690)return v<220?20:v<540?19:20;
            if(variant==3 && v<920)return v<150?20:v<765?22:20;
            variant=-1;workingPat=false;
        }
        return Math.Min(5,(int)((t-since)%820)/120);
    }
}
