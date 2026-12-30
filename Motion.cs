using System;
namespace Ashley {
// Analytic critically damped tracking. A retarget preserves both position and speed.
public sealed class Joint {
    public double x,v;
    public Joint(double initial=0){x=initial;}
    public void Move(double goal,double rate,double dt){
        if(dt<0){x=goal;v=0;return;}
        double error=x-goal, b=v+rate*error, f=Math.Exp(-rate*dt);
        x=goal+(error+b*dt)*f;v=(v-b*rate*dt)*f;
    }
}
public sealed class Arm {
    public Joint x,y,open=new Joint(),lift=new Joint(),wrist=new Joint();
    public readonly int side;
    public double fromX,fromY,fromLift,fromOpen;
    public void Capture(){fromX=x.x;fromY=y.x;fromLift=lift.x;fromOpen=open.x;}
    public Arm(int s){side=s;x=new Joint(112+s*58);y=new Joint(191);}
}
public sealed class Motion {
    public Arm left=new Arm(-1),right=new Arm(1);
    public Joint eyesX=new Joint(),eyesY=new Joint(),neckX=new Joint(),neckY=new Joint(),tilt=new Joint(),down=new Joint(),body=new Joint(),hair=new Joint(),lid=new Joint(),smile=new Joint(),worry=new Joint(),part=new Joint(),round=new Joint(),attention=new Joint(),keys=new Joint(),nap=new Joint(),spin=new Joint(),deskLevel=new Joint();
    public double blink,breath,weight,prop,phase,time,dt,age,sway,reach,activeUntil;
    public string item="";
    double previous=-1,entered,blinkTime=-9,change,exitValue;
    string last="",outgoing="";
    bool wasBlink;
    static double S(double x){return Math.Sin(x);}
    static double E(double x){x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x);}
    static double Hold(double p,double a,double b,double c,double d){return E((p-a)/(b-a))*E((d-p)/(d-c));}
    static double Mix(double a,double b,double f){return a+(b-a)*f;}
    static string Tool(string m){
        switch(m){case "eat":case "serve":case "bell":case "flower":case "help":case "rest":case "ember":return m;default:return "";}
    }
    public void Advance(string m,double t,double p,bool desk,double gx,double gy,bool blinking,double touch,double vx,double vy,Paws live){
        dt=previous<0||t<previous||t-previous>.6?-1:t-previous;
        previous=time=t; phase=p;
        if(last!=m||dt<0){
            if(item!=""&&prop>.01&&Tool(m)!=item){outgoing=item;exitValue=prop;change=t;}
            left.Capture();right.Capture();entered=t;last=m;activeUntil=t+1.15;
        }
        age=t-entered;
        if(blinking&&!wasBlink)blinkTime=t;
        wasBlink=blinking;
        blink=Hold(t-blinkTime,0,.078,.105,.224);
        double ramp=Hold(p,0,.225,.74,1);
        if(m=="sleep")ramp=E(age/.86);
        if(m=="pat")ramp=Hold(p,0,.135,.72,1);
        if(m=="hold")ramp=E(age/.22);
        if(m=="type"&&live!=null)ramp=live.intensity;
        if(m=="idle"||m=="land")ramp=0;
        weight=ramp;
        double sleep=m=="sleep"?ramp:0;
        nap.Move(sleep,m=="sleep"?8:12,dt);
        double pat=m=="pat"?ramp:0,listen=m=="listen"?ramp:0;
        double chuckle=m=="giggle"?Hold(p,.19,.32,.65,.8)*S(34*p):0;
        double b=S(1.78*t+.27*S(t*.51))+.16*S(t*3.56-.6);
        breath=Mix(b,1.35*S(1.24*t),nap.x);
        sway=.55*S(1.02*t)+.25*S(.62*t+.9);
        double turn=m=="bloom"?S(6.283*p)*ramp:0;
        double scoop=m=="eat"?Hold(p,.07,.4,.59,.93):0;
        double pour=m=="serve"?Hold(p,.075,.39,.64,.94):0;
        double wipe=m=="tear"?Hold(p,.055,.32,.6,.92):0;
        double shy=m=="giggle"?ramp:0;
        double warm=m=="ember"?Hold(p,.025,.24,.55,.89):0;
        double nod=m=="wave"?S((p-.04)*Math.PI*3.1)*ramp:0;
        double goal=listen*11.8+pat*(touch*7-3+1.65*S(t*5.7))-6*shy+1.7*chuckle-4*pour-5*wipe+9*turn+3*warm+4*nod+10*sleep;
        if(m=="dizzy")goal+=S(t*8.7)*10*ramp;
        if(m=="flower")goal-=5*ramp;
        if(m=="land")goal+=2.5*S(6.28*p)*S(3.14*p);
        double look=Math.Max(Math.Max(warm,Math.Max(scoop,pour)),Math.Max(wipe,shy))*.83;
        double lookX=warm*7+scoop*2+pour*2-wipe*4-shy*3;
        gx=Mix(gx,lookX,look);gy=Mix(gy,5,look);
        gx=(gx+3*turn)*(1-.94*pat)*(1-sleep);
        gy=gy*(1-.96*pat)*(1-sleep);
        eyesX.Move(gx,43,dt);eyesY.Move(gy,43,dt);
        neckX.Move(eyesX.x,12,dt);neckY.Move(eyesY.x,11,dt);
        tilt.Move(goal+.40*neckX.x-2.5*vx,m=="dizzy"?25:15,dt);
        double bob=m=="land"?3.7*S(p*6.28)*S(3.14*p):0;
        down.Move(sleep*10+listen*1.9+pat*(4+1.2*S(5.6*t))+2*chuckle+2.4*pour+3*scoop+wipe*2+1.6*nod-2.3*vy+bob,17,dt);
        body.Move(.12*goal-2*listen+turn*2.1+.055*neckX.x-vx*1.6,9,dt);
        hair.Move(-.136*tilt.v-.028*neckX.v+5*vx,13,dt);
        double close=Math.Max(sleep,pat);
        if(m=="giggle"||m=="eat"||m=="tear")close=Hold(p,.21,.30,.60,.74);
        if(m=="pop")close=Hold(p,.04,.17,.38,.6);
        lid.Move(close,32,dt);
        double joy=(m=="wave"||m=="pat"||m=="giggle"||m=="help"||m=="pop"||m=="bloom"||m=="flower")?ramp:0;
        // Only the tear gesture pulls up the inner brows and turns down the mouth.
        worry.Move(m=="tear"?Hold(p,0,.135,.70,.96):0,21,dt);
        smile.Move(joy,16,dt);part.Move(m=="flower"?0:joy*(.81+.14*chuckle+.08*S(16*p)),17,dt);
        round.Move(Math.Max(sleep*.64,Math.Max(listen,m=="dizzy"?ramp:0)),17,dt);
        attention.Move(listen,14,dt);spin.Move(m=="dizzy"?ramp:0,24,dt);
        keys.Move(m=="type"?ramp:0,live==null?23:55,dt);
        deskLevel.Move(desk?1:0,19,dt);
        reach=live==null?0:live.reach;
        if(outgoing!=""&&t-change<.135){item=outgoing;prop=exitValue*(1-E((t-change)/.135));}
        else{outgoing="";item=Tool(m);prop=item==""?0:Hold(p,.04,.215,.77,.965)*E(age/.17);}
        Pose(left,m,t,p,pat,listen,turn,shy,chuckle,wipe,scoop,pour);
        Pose(right,m,t,p,pat,listen,turn,shy,chuckle,wipe,scoop,pour);
    }
    void Pose(Arm a,string m,double t,double p,double pat,double listen,double turn,double shy,double chuckle,double wipe,double scoop,double pour){
        int side=a.side;bool r=side>0;
        double u=weight, x=112+side*58,y=191,open=0,roll=0;
        double homeX=x+side*(.7*breath+.55*S(1.45*t+.7*side)),homeY=y+.58*breath+.53*S(t*1.66+side*.52);
        double arc=0;
        switch(m){
            case "wave":
                if(!r){u=0;break;}
                u=Hold(p,0,.245,.71,1);double w=S((p-.2)*Math.PI*7.4)*Hold(p,.13,.29,.65,.84);
                x=167+7*w;y=143+2.8*S(p*13);roll=15*S((p-.23)*Math.PI*7.4);open=1;arc=9;break;
            case "pat":u=Hold(p,r?.03:0,r?.24:.19,r?.76:.71,1);x=112+side*28;y=148+1.4*S(t*4.3+side*.65)+side*touchOffset();arc=5;break;
            case "giggle":if(!r){u=0;break;}u=Hold(p,.03,.265,.71,.97);x=117;y=134+1.7*chuckle;arc=5;break;
            case "listen":if(!r){u=0;break;}u=Hold(p,.06,.32,.68,.97);x=134;y=143;arc=4;break;
            case "tear":
                if(!r){u=wipe;x=84+3.2*S(24*p)*Hold(p,.27,.39,.56,.7);y=120+1.8*S(24*p+.4);roll=-7*S(p*24);arc=6;}
                else{u=Hold(p,.02,.27,.68,.96);x=125;y=166;arc=3;}break;
            case "bloom":u=Hold(p,r?.07:0,r?.37:.29,r?.74:.67,1);x=112+side*57+8*turn;y=150+side*turn*9+2*S(10*p);open=1;roll=12*turn;arc=8;break;
            case "ember":if(!r){u=0;break;}u=Hold(p,0,.29,.72,1);x=161;y=157+1.1*breath;arc=6;break;
            case "bell":if(!r){u=0;break;}x=171+4*S(p*30);y=151+2*S(p*30+1.5);arc=7;break;
            case "flower":if(!r){u=0;break;}x=161+2*S(p*6);y=165+2*S(t*3);arc=7;break;
            case "help":case "rest":x=112+side*38;y=173+1.5*S(t*3);arc=7;break;
            case "eat":if(!r){u=0;break;}u=Hold(p,0,.18,.82,1);x=188-63*scoop;y=181-40*scoop-9*S(scoop*Math.PI);roll=-8*scoop;break;
            case "serve":u=r?Hold(p,0,.15,.82,1):Hold(p,.11,.37,.63,.9);x=r?189-55*pour:90;y=181-8*pour-10*S(pour*Math.PI);arc=r?0:5;break;
            case "pop":x=112+side*56;y=147;open=1;arc=7;break;
            case "sleep":x=112+side*23;y=170+breath*.5;arc=5;break;
            case "hold":if(r){x=122;y=148+breath;}else{x=90;y=161+breath;}break;
            case "type":u=0;break;
            default:u=0;break;
        }
        double speed=m=="type"?45:m=="wave"||m=="bell"?32:23;
        // An interrupted gesture starts at the current wrist, without a detour to rest.
        double carry=a.fromLift>.15&&m!="idle"&&m!="land"&&m!="type"&&m!="sleep"?1-E(age/.38):0;
        double keep=carry*(1-u);
        a.x.Move(Mix(Mix(homeX,a.fromX,carry),x,u)+side*arc*S(u*Math.PI)*(1-carry),speed,dt);
        a.y.Move(Mix(Mix(homeY,a.fromY,carry),y,u)-3.5*S(u*Math.PI)*(1-carry),speed,dt);
        a.open.Move(open*u+a.fromOpen*keep,26,dt);a.lift.Move(u+a.fromLift*keep,20,dt);
        a.wrist.Move(roll*u-.09*side*a.x.v,16,dt);
    }
    double touchOffset(){return tilt.x*.19;}
}
}


