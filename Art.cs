using System;
using System.Windows;
using System.Windows.Media;
using System.Globalization;
using System.Collections.Generic;

namespace Ashley {
// One stroke per physical down edge. Preserve a visible contact and release
// even if several events arrive before the next frame. No key values stored.
public sealed class Paws {
    class Stroke {
        public int queued,contacts;
        bool peak,active;
        double begin,span;
        public double depth;
        public bool Busy {get{return active||queued>0;}}
        public void Hit(double now,double length){
            if(active){queued++;return;}
            begin=now;span=length;peak=false;active=true;depth=0;
        }
        public void Step(double now){
            if(!active){
                if(queued==0)return;
                queued--;Hit(now-.04,.078);
            }
            double u=Math.Max(0,(now-begin)/span);
            if(!peak){
                if(u<.22&&queued==0){depth=.15+.85*u/.22;return;}
                peak=true;contacts++;depth=1;return;
            }
            if(queued>0||u>=1){depth=0;active=false;return;}
            double k=Math.Max(0,(u-.29)/.71);depth=1-k*k*(3-2*k);
        }
    }
    Stroke l=new Stroke(),r=new Stroke(),mouse=new Stroke();
    bool nextRight;
    double lastKey=-20,lastMouse=-20,previous=-1;
    public double intensity=1;
    public double left,right,click,reach;
    public int keyHits{get{return l.contacts+r.contacts;}}
    public int clicks{get{return mouse.contacts;}}
    public bool Live(double t){return t-Math.Max(lastKey,lastMouse)<1.25||l.Busy||r.Busy||mouse.Busy;}
    public void Key(double t){
        double span=Math.Max(.085,Math.Min(.18,(t-lastKey)*1.12));
        if((nextRight||l.Busy)&&!r.Busy&&t-lastMouse>.59&&!mouse.Busy){
            r.Hit(t,span);nextRight=false;
        }else{l.Hit(t,span);nextRight=true;}
        lastKey=t;
    }
    public void Click(double t){
        mouse.Hit(t,Math.Max(.08,Math.Min(.16,(t-lastMouse)*.83)));lastMouse=t;
    }
    public void Step(double t){
        intensity=Math.Min(1,Math.Max(0,(1.25-(t-Math.Max(lastKey,lastMouse)))/.19));
        if(l.Busy||r.Busy||mouse.Busy)intensity=1;
        l.Step(t);
        double dt=previous<0?.016:Math.Max(0,Math.Min(.04,t-previous));previous=t;
        bool goMouse=!r.Busy&&(mouse.Busy||t-lastMouse<.43);
        reach=Math.Max(0,Math.Min(1,reach+(goMouse?1:-1)*dt/.105));
        if(r.Busy)r.Step(t);
        else if(reach>=.999)mouse.Step(t);
        left=l.depth;right=r.depth;click=mouse.depth;
    }
}
// Measure displacement in window widths. A stationary drag settles to the idle pose.
public sealed class DragMotion {
    public double X,Y;
    double lastX,lastY,lastT;
    public void Begin(double x,double y,double now){
        lastX=x;lastY=y;lastT=now;X=Y=0;
    }
    public void Step(double x,double y,double now,double width,bool held){
        double dt=Math.Max(.001,now-lastT);
        double divisor=Math.Max(1,width)*dt*1.7;
        double k=1-Math.Exp(-dt*(held?13:18));
        X+=((held?Math.Tanh((x-lastX)/divisor):0)-X)*k;
        Y+=((held?Math.Tanh((y-lastY)/divisor):0)-Y)*k;
        lastX=x;lastY=y;lastT=now;
    }
}
public partial class Art {
    public const double W=440, H=432;
    const string ink="#2D1C31",pink="#FFE1E4",yellow="#FFD363",teal="#89D6C7",blue="#96CBDC";
    static Dictionary<string,Brush> colors=new Dictionary<string,Brush>();
    static Dictionary<string,Geometry> paths=new Dictionary<string,Geometry>();
    static Dictionary<string,Pen> pens=new Dictionary<string,Pen>();
    static Brush B(string c){
        if(c==null)return null;
        Brush b;
        if(!colors.TryGetValue(c,out b)){
            if(c=="#ED92AA")b=new LinearGradientBrush(Color.FromRgb(92,39,78),Color.FromRgb(255,168,177),90);
            else if(c=="#A4456A")b=new LinearGradientBrush(Color.FromRgb(98,41,77),Color.FromRgb(186,85,116),90);
            else if(c=="#FFF0E9")b=new LinearGradientBrush(Color.FromRgb(255,247,240),Color.FromRgb(255,234,229),90);
            else if(c=="#A2AACA")b=new LinearGradientBrush(Color.FromRgb(181,189,218),Color.FromRgb(146,155,190),new Point(0,25),new Point(0,174)){MappingMode=BrushMappingMode.Absolute};
            else if(c=="#E9E3E9")b=new LinearGradientBrush(Color.FromRgb(248,241,241),Color.FromRgb(213,203,221),new Point(0,25),new Point(0,174)){MappingMode=BrushMappingMode.Absolute};
            else if(c=="#38384A")b=new LinearGradientBrush(Color.FromRgb(74,71,87),Color.FromRgb(50,48,67),77);
            else if(c=="#6F779D")b=new LinearGradientBrush(Color.FromRgb(68,70,102),Color.FromRgb(126,132,168),75);
            else if(c=="#383449")b=new LinearGradientBrush(Color.FromRgb(85,77,97),Color.FromRgb(48,35,54),65);
            else b=(Brush)new BrushConverter().ConvertFromString(c);
            b.Freeze(); colors[c]=b;}
        return b;
    }
    public readonly DragMotion drag=new DragMotion();

    Pen P(double w,string c=ink){
        if(w<=0)return null; 
        string k=c+w.ToString(CultureInfo.InvariantCulture);Pen p;
        if(!pens.TryGetValue(k,out p)){
            p=new Pen(B(c),w){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            p.Freeze();pens[k]=p;
        }return p;
    }
    DrawingContext g;
    void Path(string d,string f=null,double w=1.9,string c=ink){
        Geometry a;
        if(!paths.TryGetValue(d,out a)){a=Geometry.Parse(d);a.Freeze();paths[d]=a;}
        g.DrawGeometry(B(f),P(w,c),a);
    }
    void E(double x,double y,double a,double b,string f,double w=0){g.DrawEllipse(B(f),P(w),new Point(x,y),a,b);}
    void R(double x,double y,double a,double b,double r,string f,double w=1.9){g.DrawRoundedRectangle(B(f),P(w),new Rect(x,y,a,b),r,r);}
    void L(double x,double y,double a,double b,double w=1.9,string c=ink){g.DrawLine(P(w,c),new Point(x,y),new Point(a,b));}
    void T(double x,double y){g.PushTransform(new TranslateTransform(x,y));}
    void A(double deg,double x=0,double y=0){g.PushTransform(new RotateTransform(deg,x,y));}
    void S(double x,double y,double u=0,double v=0){g.PushTransform(new ScaleTransform(x,y,u,v));}
    void End(int n=1){while(n-->0)g.Pop();}
    static double sin(double v){return Math.Sin(v);}
    static double ease(double x){x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x);}
    static double pulse(double p,double a,double b,double c){return ease((p-a)/(b-a))*(1-ease((p-b)/(c-b)));}
    void Spark(double x,double y,double s,string color=yellow){
        T(x,y);S(s,s);Path("M0 -20 Q3 -3 16 0 Q3 3 0 20 Q-4 3 -16 0 Q-3 -4 0 -20Z",color,2.9);End(2);
    }
    void Note(double x,double y,double s){
        T(x,y);S(s,s);Path("M-1 7 L-1 -18 Q17 -16 13 -2 Q10 -8 3 -8 L4 9 C4 20 -15 18 -14 10 Q-13 4 -1 7Z",ink,1.7);End(2);
    }
    void Heart(double x,double y,double scale){
        T(x,y);S(scale,scale);Path("M0 16 C-40 -9 -12 -29 0 -12 C15 -29 39 -9 0 16Z","#FF9FA8",2.7);End(2);
    }
    public int outfit;
    public double touch;
    const string skin="#FFF0E9",rose="#F8C7BD",ivory="#FFFCFA",moss="#91B29C",dark="#33283E",cloth="#383449",gold="#F6C16D";
    string shade{get{return outfit==2?"#BDB3C4":"#6F779D";}}
    string Sleeve{get{return outfit==0?"#504959":outfit==1?cloth:ivory;}}
    void LiftedArm(Arm a){
        double show=ease((a.lift.x-.055)/.43);
        if(show<=0)return;
        // Disappear independently beneath the curls as each wrist drops.
        g.PushOpacity(show);
        T(-a.side*(1-show)*10,11*(1-show));
        S(.74+.26*show,.68+.32*show,112+36*a.side,179);
        DrawArm(a);
        End(3);
    }

    // Each arm runs from the shoulder through a movable elbow to a cuff and fingers.
    void DrawArm(Arm a){
        int side=a.side;
        double u=a.lift.x,x=(a.x.x-112)*side,y=a.y.x;
        double ex=37+3*u+2*sin(u*Math.PI),ey=166+17*u+6*sin(u*Math.PI);
        double angle=Math.Atan2(x-ex,ey-y)*180/Math.PI;
        if(angle< -90)angle+=360;
        // A foreshortened forearm points toward the viewer; retain a stable cuff.
        double fore=Math.Sqrt((x-ex)*(x-ex)+(y-ey)*(y-ey));
        double mix=ease((fore-7)/11);
        double target=134-122*u;
        if(angle-target>180)angle-=360;
        angle=target+(angle-target)*mix;
        double d=Math.Max(11,fore);
        T(112,0);S(side,1);
        Path("M30 158 Q38 149 44 160 Q48 171 46 182 Q42 190 31 185 Q27 177 30 158Z",Sleeve,1.8);
        T(x,y);A(angle);
        var arm=new StreamGeometry();
        double width=outfit==0?9.35:8.8;
        using(var s=arm.Open()){
            s.BeginFigure(new Point(-width,4),true,true);
            s.QuadraticBezierTo(new Point(-width-1,d*.66),new Point(-7.4,d+2),true,true);
            s.BezierTo(new Point(-6,d+10),new Point(7,d+10),new Point(8.2,d),true,true);
            s.QuadraticBezierTo(new Point(10,d*.6),new Point(width,4),true,true);
        }
        arm.Freeze();g.DrawGeometry(B(Sleeve),P(1.9),arm);
        Path("M-7 7 L-6 15 L-4 10Z",outfit==2?"#D4CBD5":"#29273D",0);
        A(Math.Max(-19,Math.Min(19,a.wrist.x))-5-8*a.open.x,0,2);
        double f=a.open.x;
        S(-.89-.08*f,.88+.13*f,0,2);
        // Rounded fingertips, a short thumb, and a palm that opens for a wave.
        var palm=new StreamGeometry();
        using(var s=palm.Open()){
            s.BeginFigure(new Point(-5,4),true,true);
            s.BezierTo(new Point(-11,-.5),new Point(-10,-6),new Point(-6.2,-3.8),true,true);
            s.BezierTo(new Point(-7,-9-6*f),new Point(-4,-11-7*f),new Point(-2.6,-7-2*f),true,true);
            s.BezierTo(new Point(-2,-11-8*f),new Point(1,-12-8*f),new Point(1.8,-7-2*f),true,true);
            s.BezierTo(new Point(3,-10-6*f),new Point(6,-9-6*f),new Point(5.5,-5-1*f),true,true);
            s.BezierTo(new Point(9,-8-3*f),new Point(9.5,0),new Point(5,4),true,true);
        }
        palm.Freeze();g.DrawGeometry(B(skin),P(1.8),palm);
        Path("M-6 -3 Q-4 -3 -4 -1 M-2.6 -7 L-2.4 -5.8 M1.8 -7 L1.8 -6",null,.9,"#D5988C");
        End(2);
        Path("M-9.5 2 Q0 3 9.5 2 L10 9 Q0 11 -10 9Z",outfit==0?"#E7E6F3":outfit==1?"#373247":"#FFF2D8",1.7);
        Path("M-8 6 Q0 8 8 6",null,1.05,outfit==0?"#ABB0C5":gold);
        if(outfit==2){E(0,6,1.8,1.8,gold,1);}
        End(4);
    }
    void Grip(double x,double y,int side,double deg){
        T(x,y);A(deg);S(side,1);
        Path("M4 -4 C1 -7 -5 -5 -5 -2 Q-6 2 -3 4 Q2 6 5 2",skin,1.55);
        Path("M-4 -1 L-1 -1 M-4 1.5 L-1 1.5",null,.8,"#C88A86");End(3);
    }
    void Mouth(){
        double f=motion.smile.x,o=motion.part.x,r=motion.round.x;
        double w=(outfit==1?4.95:outfit==0?3.55:3.05)+f*1.05-r*.92;
        double baseCurve=outfit==1?3.15:-1.38;
        double y=(outfit==1?129.7:131.2)+.65*r+.8*motion.worry.x;
        double curve=(baseCurve+(-2.35-baseCurve)*motion.worry.x)*(1-f)+f*2.6;
        var lip=new StreamGeometry();
        using(var s=lip.Open()){
            s.BeginFigure(new Point(112-w,y),true,true);
            s.QuadraticBezierTo(new Point(112,y+curve-4.0*r),new Point(112+w,y),true,true);
            s.QuadraticBezierTo(new Point(112,y+curve+8.3*o+5*r),new Point(112-w,y),true,true);
        }
        lip.Freeze();g.DrawGeometry(B("#F79CA4"),P(1.19),lip);
    }

    void Cup(double x,double y,double t){
        T(x,y);E(13,0,6,5,ivory,2);E(13,0,3,2,"#A57256");
        Path("M-13 -8 Q-12 12 -4 12 L4 12 Q12 12 13 -8Z","#F9F4EC",2);
        E(0,-8,13,3.4,"#915B46",1.7);E(-2,-8,5,1.4,"#E8CBA7");
        T(sin(t*4),-1);Path("M-4 -13 C1 -20 -8 -20 -4 -25 M3 -15 C8 -21 0 -22 4 -27",null,1.9,"#EBCDC4");End(2);
    }
    // Both ends of the sleeve have a round cap. A swept centreline keeps the same
    // width on a diagonal and leaves the end of the forearm inside the cuff.
    void TypeArm(int side,double x,double y,double offset,double reach){
        Motion h=motion;
        double sx=112+side*(22+5*reach)+.19*h.neckX.x+.65*h.sway-.15*h.tilt.x;
        double sy=149.2+6*reach+.54*h.breath+.42*h.down.x+side*.31*h.tilt.x-offset;
        double wx=x,wy=y-8.7;
        double bend=side*(2.7-1.25*reach);
        var seam=new StreamGeometry();
        using(var path=seam.Open()){
            path.BeginFigure(new Point(sx,sy),false,false);
            path.QuadraticBezierTo(new Point((sx+wx)*.5+bend,(sy+wy)*.5+1.3),new Point(wx,wy),true,true);
        }
        seam.Freeze();
        g.DrawGeometry(null,P(17.8),seam);
        g.DrawGeometry(null,P(14.0,Sleeve),seam);
        L(sx+side*2,sy-3,sx+side*3.5,sy+.5,1.25,outfit==2?"#E8D7DF":"#796F85");
        TypePalm(side,x,y,reach);
    }
    void TypePalm(int side,double x,double y,double reach){
        T(x,y);S(-side*.90,.88);A(6-12*reach,0,-8);
        Path("M-9 -11 Q0 -13 9 -11 L10 -3 Q0 0 -10 -3Z",outfit==1?"#55495E":ivory,1.55);
        Path("M-8 -8 Q0 -6 8 -8",null,1.18,outfit==0?"#B8ADC4":gold);
        E(-6,-7,1.55,1.55,gold,.8);
        if(outfit==1)Path("M-9 -6 Q0 -4 9 -6 L10 -3 Q7 0 5 -2 Q2 1 0 -1 Q-3 1 -5 -2 Q-8 0 -10 -3Z","#F4EBE9",1.05);
        Path("M-9 -1 Q-9 -6 0 -6 Q9 -6 10 2 C11 6 8 7 6 4 C7 10 2 10 1 6 C1 11 -4 10 -4 6 Q-9 9 -9 3Z",skin,1.75);
        Path("M6 4 L5 2 M-4 6 L-4 4 M1 6 L1 4",null,.9,"#BD817B");End(3);
    }
    // The view is across the desk. The space bar is nearest the typist.
    // Her fingers sit between the key bed and the back of the paper carriage.
    readonly Joint carriage=new Joint(),feed=new Joint();
    int lastPageLine;
    double carriageTime=-1;
    void WritingDesk(double t,double k,double l,double r,double click,Paws live){
        const string brass="#D9A362",shine="#FFE2A0",enamel="#354F50",shadow="#233137";
        double reach=ease(motion.reach);
        int taps=live==null?(int)(t*8):live.keyHits;
        double dt=carriageTime<0||t-carriageTime>.4||t<carriageTime?-1:t-carriageTime;
        carriageTime=t;
        int line=taps/15;
        if(line!=lastPageLine&&dt>=0)feed.x=2.4;
        lastPageLine=line;
        feed.Move(0,11,dt);
        carriage.Move(((taps%15)-7)*.39,35,dt);
        double leftX=89.5,rightX=134.5+28.5*reach;
        double leftY=163.1+5.4*l,rightY=163.1+5.4*r+17.4*reach+4.5*click-6*sin(reach*Math.PI);
        double offset=8*(1-k);
        T(0,offset);
        // The work surface continues under the entire key bed.
        Path("M43 167 L181 167 L196 198 L196 207 Q196 211 191 211 L32 211 Q27 211 27 207 L27 198Z","#663B37",2.15);
        Path("M43 167 L181 167 L196 198 Q197 202 191 202 L32 202 Q25 202 27 198Z","#AE6C49",2);
        Path("M49 170 L175 170 L186 198 L37 198Z","#66544B",1.05,brass);
        L(32,205,191,205,1.2,brass);
        for(int j=0;j<2;j++){double x=j==0?34:189;E(x,207,1.4,1.4,shine,.6);}
        E(112,197,41,4,"#472F32");E(163,195,13,3,"#472F32");
        T(112,0);
        Path("M-31 166 Q-31 163 -27 163 L27 163 Q31 163 31 166 L37 190 L-37 190Z",shadow,1.9);
        Path("M-29 167 L29 167 L32 179 L-32 179Z",enamel,1.1);
        R(-14,164.7,28,3.4,1.5,brass,1);
        L(-11,165.65,11,165.65,.7,shine);
        for(int j=0;j<2;j++)for(int i=0;i<9+j;i++){
            double x=(i-4-j*.5)*6.2,y=170.3+j*5.2;
            double press=j==1&&i==1?l:j==1&&i==8?r:0;
            E(x,y+1.25,2.73,2.15,"#182129",.55);
            E(x,y+press*1.5,2.65,2.07,press>.5?brass:"#F8E5BE",.82);
            L(x-.62,y+press*1.5,x+.62,y+press*1.5,.6,"#684734");
        }
        End();
        T(13,0);E(150,190,10.4,7.8,shadow,1.3);
        E(150,187.6+1.65*click,10,7.9,"#A76643",1.7);
        Path("M142 189 Q150 196 158 189",null,1.1,brass);
        L(150,180+click,150,186+click,1.45);E(150,184+click,1.3,2.2,shine,.7);
        if(click>.6){L(162,178,165,175,1.35,shine);L(164,182,168,181,1.25,shine);}
        End();
        TypeArm(-1,leftX,leftY,offset,0);
        TypeArm(1,rightX,rightY,offset,reach);
        // The viewer sees the blank reverse. The return lever is on the viewer's right.
        T(112,0);
        T(carriage.x,0);
        R(-31,179,62,7.5,2,shadow,1.5);
        L(-37,182,37,182,2.2,brass);
        T(0,-feed.x-.35*Math.Max(l,r));
        Path("M-13.8 186 L-13.8 156 Q-14 153 -16 152 Q-2 153.6 11 152 Q14 152 13.8 156 L13.8 186Z","#FFF4D8",1.55);
        Path("M-13 155 Q-2 156.6 13 155",null,.75,"#EACC9C");
        Path("M-13 171 Q-9 173 13 171 L13 184 L-13 184Z","#F6E3C2",0);
        L(-11.5,157,-11.5,169,1.1,"#FFFDF3");
        End();
        // Brass paper support on the back of the platen.
        Path("M-8 179 L-8 166 Q-8 164 -6 164 L6 164 Q8 164 8 166 L8 179",null,2.15,"#4A3131");
        Path("M-8 179 L-8 166 Q-8 164 -6 164 L6 164 Q8 164 8 166 L8 179",null,.88,brass);
        Path("M27 182 L32 176 L38 176",null,3.2);
        Path("M27 182 L32 176 L38 176",null,1.35,brass);
        for(int j=-1;j<=1;j+=2){
            R(j*34-2.35,177.5,4.7,9.6,1.8,brass,1.4);
            L(j*34,179,j*34,182,.95,shine);
        }
        R(-29,179,58,5.9,2,shadow,1.3);
        L(-26,180.5,26,180.5,1.1,"#8C8B80");
        L(-24,178.5,24,178.5,2.9,ink);L(-24,178.5,24,178.5,1.35,brass);
        for(int j=-1;j<=1;j+=2)R(j*11-1.6,176.4,3.2,4.2,1,shadow,1);
        End();
        // Closed enamel rear casing with two feet and a brass star.
        R(-31,195,9,4.5,1.5,ink,1);R(22,195,9,4.5,1.5,ink,1);
        Path("M-34 185 Q-34 182 -29 182 L29 182 Q34 182 34 185 L36 194 Q36 198 32 198 L-32 198 Q-36 198 -36 194Z",shadow,1.9);
        Path("M-32 185 Q-31 183 -28 183 L28 183 Q31 183 32 185 L33 194 L-33 194Z",enamel,1.25);
        L(-29,184.8,29,184.8,1,"#739088");
        L(-25,189.8,25,189.8,1.25,brass);
        for(int j=-1;j<=1;j+=2){
            E(j*28.4,189.8,1.4,1.4,brass,.7);
            L(j*17,192,j*8,192,1,brass);
        }
        E(0,189.5,6.6,5.2,brass,1.1);E(0,189.5,4.9,3.8,shadow,.75);
        Path("M0 186 L1.2 188.4 L3.6 189.5 L1.2 190.6 L0 193 L-1.2 190.6 L-3.6 189.5 L-1.2 188.4Z",shine,0);
        End(2);
    }
    void Desk(double t){
        Path("M32 181 L190 181 L207 198 L207 208 Q207 212 201 212 L22 212 Q16 212 16 208 L16 198Z","#9A6557",2.3);
        Path("M32 181 L190 181 L207 198 Q210 202 202 202 L20 202 Q14 202 16 198Z","#E2AD85",2.15);
        L(21,205,201,205,1.4,"#F2CB9F");
        {
            E(42,192,19,4,"#FAE7D2",1.6);
            Path("M29 190 L32 179 Q41 176 50 179 L54 190 Q43 195 29 190Z","#FFD58E",1.7);
            E(41,179,10,3,"#994D36",1.6);E(43,174,3.6,3.6,"#CF485C",1.4);
            Path("M44 171 Q45 165 51 166",null,1.5);
            if(t>=0)Cup(181,179,t);
        }
    }
    void Flower(double x,double y,double t){
        T(x,y);A(10*sin(t*3));L(0,2,0,40,3.8);L(0,2,0,40,2,"#859A6A");
        Path("M0 27 Q1 15 14 17 Q10 26 0 27Z M0 31 Q-13 30 -14 20 Q-4 19 0 31Z",moss,1.5);
        for(int i=0;i<6;i++){A(i*60);E(0,-8,5,7,ivory,1.5);End();}
        E(0,0,5,5,yellow,1.6);End(2);
    }
    public readonly Motion motion=new Motion();
    public void Draw(DrawingContext dc,string m,double t,double p,bool desk,double dx,double dy,bool blink,double wig,Paws live=null){
        bool carried=m=="hold"||m=="land";
        motion.Advance(m,t,p,desk,dx,dy,blink,touch,carried?drag.X:0,carried?drag.Y:0,live);
        Paint(dc,m,t,p,wig,live);
    }
    void Paint(DrawingContext dc,string m,double t,double p,double wig,Paws live){
        g=dc;S(2,2);T(-2,0);
        Motion h=motion;
        double a=h.weight,b=h.breath;
        double l=live==null?(m=="type"?(1+sin(t*25))*.5:0):live.left,r=live==null?(m=="type"?(1-sin(t*25))*.5:0):live.right;
        double c=live==null?0:live.click,k=h.keys.x;
        A(h.body.x+.36*h.sway,112,181);T(0,.55*b);
        Portrait(h,t,k*(l+r+c)*.85,wig,m,p);
        string item=h.item;double show=h.prop;
        bool cup=item=="serve"||item=="eat";
        if(k<.999){
            g.PushOpacity(1-k);
            LiftedArm(h.left);LiftedArm(h.right);
            End();
        }
        End(2);
        double desk=h.deskLevel.x;
        if(desk>.002&&k<.999){
            g.PushOpacity(desk*(1-k));T(0,(1-desk)*20);
            Desk(-1);
            if(!cup||show<.999){g.PushOpacity(cup?1-show:1);Cup(181,179,t);End();}
            End(2);
        }
        if(k>.001){
            g.PushOpacity(k);WritingDesk(t,k,l,r,c,live);End();
        }
        A(h.body.x+.36*h.sway,112,181);T(0,.55*b);
        double rx=h.right.x.x,ry=h.right.y.x;
        if(show>.001){
            g.PushOpacity(show);
            if(item=="eat"){
                T(rx-14,ry-3);A(-9*Window(p,.29,.42,.57,.73));Cup(0,0,t);End(2);Grip(rx,ry-2,1,-16);
            }else if(item=="serve"){
                double q=Window(p,.075,.39,.64,.94),z=1+.32*q;
                T(rx-16*z,ry-10*z);S(z,z);E(0,12,21,4.5,ivory,1.7);
                Cup(0,-2,t);Path("M-4 -10 C-9 -13 0 -14 0 -11 C1 -14 9 -13 4 -10 L0 -8Z","#F6E5CB",.6,"#F6E5CB");End(2);
                Grip(rx-1,ry,1,2);g.PushOpacity(ease((q-.76)/.22));Grip(rx-1-30*z,ry,-1,-2);End();
                if(q>.94)Spark(150,139+sin(t*4)*3,.39*ease((q-.94)/.06));
            }else if(item=="flower"){
                Flower(rx,ry-37,t);Grip(rx,ry,1,-18);Spark(rx+18,ry-46,.37*show);
            }else if(item=="bell"){
                T(rx+4,ry-11);A(24*sin(p*30-.75)*show);E(0,-6,3,5,"#AA643F",1.8);
                E(0,15,3,4,"#F29F46",1.6);Path("M-12 13 Q-8 9 -8 2 A8 8 0 0 1 8 2 Q8 9 12 13Z",yellow,2);End(2);
                Grip(rx,ry,1,5);Note(192,119+5*sin(t*7),.64);Note(203,98+4*sin(t*7),.51);
            }else if(item=="help"||item=="rest"){
                T(0,ry-173);R(72,151,80,32,5,"#FDF7E8",2.1);
                var tx=new FormattedText(item=="help"?"加 油 !":"休息啦",CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),16,B(shade),1.0);
                g.DrawText(tx,new Point(112-tx.Width/2,155));Grip(74,173,-1,0);Grip(150,173,1,0);End();
            }else if(item=="ember"){
                T(rx,ry-9);S(show,show*(1+.045*sin(t*10)));A(5*sin(t*8));
                Path("M0 4 C-18 4 -16 -14 -10 -19 Q-9 -12 -6 -13 C-10 -24 4 -28 0 -39 Q12 -30 9 -15 L14 -21 Q23 1 0 4Z","#FF7744",2);
                Path("M0 2 C-9 0 -7 -11 2 -19 Q2 -14 6 -10 Q10 0 0 2Z",yellow,0);End(3);
                for(int j=0;j<5;j++){double f=(j*.2+t*.63)%1;Spark(rx+9+14*sin(j*4+f*6),ry-20-f*82,.28*sin(f*Math.PI)*show,"#FFB142");}
            }
            End();
        }
        if(m=="bloom"){
            for(int j=0;j<6;j++)Spark(112+87*sin(j*1.047+p*5),100+76*sin(j*1.047+p*5+1.57),(.37+.12*sin(t*7+j))*a,j%2==0?"#AACFFF":"#FFE085");
        }else if(m=="giggle"){
            g.PushOpacity(Window(p,.24,.39,.66,.77));Path("M43 97 Q36 92 34 86 M39 105 L28 101",null,2.6,"#C66272");End();
        }else if(m=="pat"){
            for(int i=0;i<3;i++){
                double f=(t*.84+i/3.0)%1;
                Heart((i==1?34:185)+sin(f*5+i)*7,89-66*f,(.55+.29*(i%2))*sin(Math.PI*f)*a);
            }
        }else if(m=="pop"){
            for(int j=0;j<2;j++){
                double f=Math.Max(0,Math.Min(1,(p-.16*j)*1.4));if(f<=0||f>=1)continue;
                T(j==0?37:185,j==0?57:38);g.PushOpacity(1-f*f);
                for(int i=0;i<9;i++){A(40*i);Spark(0,-30*f,(.19+.16*sin(f*Math.PI)),i%2==0?yellow:"#FF96AC");End();}
                End(2);
            }
        }else if(m=="dizzy"){for(int i=0;i<3;i++)Spark(112+84*sin(t*6+i*2.1),24+12*sin(t*6+1.5+i*2.1),.53*a);}
        if(h.nap.x>.02){
            g.PushOpacity(h.nap.x);T(179,54+4*sin(t*2));for(int i=0;i<2;i++){Path("M0 0 L10 0 L0 10 L10 10",null,4,ivory);Path("M0 0 L10 0 L0 10 L10 10",null,2,shade);T(12,-15);S(1.3,1.3);}End(6);
        }
        End(4);
    }
    static double Window(double p,double a,double b,double c,double d){return ease((p-a)/(b-a))*ease((d-p)/(d-c));}
}
}


