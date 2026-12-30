using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Forms=System.Windows.Forms;
using Menu=System.Windows.Controls.ContextMenu;
using Item=System.Windows.Controls.MenuItem;
[assembly:System.Reflection.AssemblyTitle("Ashley · 厄什栗")]
[assembly:System.Reflection.AssemblyVersion("1.2.3.0")]
namespace Ashley {
class Stage:FrameworkElement {
    public Stage(){RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);}
    public Art art=new Art();
    public Paws live;
    public string mode="idle";
    public double t,p,dx,dy,wig;
    public bool blink,desk;
    protected override void OnRender(DrawingContext g){
        g.PushTransform(new ScaleTransform(ActualWidth/440,ActualHeight/432));
        art.Draw(g,mode,t,p,desk,dx,dy,blink,wig,live);
        g.Pop();
    }
}
class Pet:Window {
    Pref o;
    Platform sys=new Platform();
    Stage stage=new Stage();
    Forms.NotifyIcon tray;
    Menu menu;
    DispatcherTimer loop=new DispatcherTimer();
    Stopwatch clock=Stopwatch.StartNew();
    Random rng=new Random();
    Window bubble;
    TextBlock text;
    TextBox input;
    Button reply,send;
    bool editing,drag,down,fullscreen,manualSleep,testing,closing,dirty;
    double nextPaint;
    Paws paws=new Paws();
    double start,until,lastClick=-10,lastDrag=-10,mouseWig=-1,nextBlink=2,nextCheck,nextAuto,nextTalk,nextSave,hideAt,restAt,oldX,oldY,blinkAt=-1;
    int hits,shakes;
    Point pressed;
    string action="idle";
    double Now{get{return clock.Elapsed.TotalSeconds;}}
    bool Busy{get{return editing||down||(menu!=null&&menu.IsOpen);}}
    Forms.Screen Screen{get{return sys.ScreenAt(Left+Width*.5,Top+Height*.65);}}
    Rect Area{get{return sys.Bounds(Screen);}}
    string Pick(params string[] lines){return lines[rng.Next(lines.Length)];}
    string Mood{get{return new[]{"核对证词","在等一支舞","余烬未熄"}[o.outfit];}}
    public Pet(bool test){
        testing=test;o=test?new Pref():Pref.Load();stage.art.outfit=o.outfit;
        Title="Ashley · 厄什栗";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;Background=Brushes.Transparent;Topmost=o.pin;ShowInTaskbar=false;ShowActivated=false;
        WindowStartupLocation=WindowStartupLocation.Manual;Left=0;Top=0;Width=o.width;Height=Width*432/440;
        Content=stage;stage.Cursor=Cursors.Hand;stage.desk=o.desk;
        SourceInitialized+=Init;
        MouseLeftButtonDown+=Press;MouseMove+=MovePet;MouseLeftButtonUp+=Release;
        MouseRightButtonUp+=delegate{if(!down)OpenMenu();};
        MouseEnter+=delegate{if(action=="sleep"&&!fullscreen)Wake();};
        LostMouseCapture+=delegate{if(down)FinishDrag();};
        Closed+=delegate{
            closing=true;loop.Stop();if(!test)Save();
            if(tray!=null){tray.Visible=false;tray.Dispose();}
            sys.Close();Application.Current.Shutdown();
        };
    }
    void Init(object sender,EventArgs e){
        sys.handle=new WindowInteropHelper(this).Handle;
        var src=HwndSource.FromHwnd(sys.handle);src.AddHook(sys.Hook);sys.dpi=src.CompositionTarget.TransformToDevice.M11;
        if(double.IsNaN(o.left)||double.IsNaN(o.top)||!o.remember)Home(false);
        else {Left=o.left;Top=o.top;Clamp();}
        BubbleInit();
        sys.onInput=React;
        if(!testing&&!Connect(o.linkEnabled,o.typingSync,o.clickSync,o.sync,o.stats)){
            o.linkEnabled=o.stats=false;
            MessageBox.Show("Windows 未能开启联动。可以在右键菜单「跟打与统计」中重新开启。");
        }
        Apply();
        {
            tray=new Forms.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath),Text="Ashley  ·  双击找回厄什栗",Visible=true};
            tray.MouseClick+=delegate(object s,Forms.MouseEventArgs a){if(a.Button==Forms.MouseButtons.Right)Dispatcher.BeginInvoke((Action)OpenMenu);};
            tray.DoubleClick+=delegate{Home(true);};
        }
        Schedule();nextAuto=Now+rng.Next(32,54);
        if(!testing){
            loop.Interval=TimeSpan.FromMilliseconds(42);loop.Tick+=Tick;loop.Start();
            Dispatcher.BeginInvoke((Action)delegate{
                if(!sys.Full(Screen)&&!o.pass){Do("wave");Say(new[]{"侦探，我是厄什栗。今天的卷宗，放在您手边了。","侦探，今天也一起走吧。您还记得那家店吗？","侦探，我回来了。这次，您想从哪件事问起？"}[o.outfit],5);}
            },DispatcherPriority.ApplicationIdle);
        }
    }
    bool Connect(bool enabled,bool keys,bool clicks,bool wiggle,bool counts){
        return testing||sys.Listen(enabled&&keys,enabled&&(clicks||wiggle),counts);
    }
    void React(int type){
        if(o.stats){o.Count(type);dirty=true;}
        if(!o.linkEnabled||editing||manualSleep||down||drag||action=="hold"||fullscreen&&o.full==2)return;
        if(!testing&&(menu!=null&&menu.IsOpen||type==1&&!o.pass&&(IsMouseOver||bubble.IsMouseOver)))return;
        double t=Now;
        if(type>0&&o.sync)mouseWig=t+.32;
        if(type==0&&o.typingSync)paws.Key(t);
        else if(type==1&&o.clickSync)paws.Click(t);
        else return;
        if(action!="rest"&&action!="tear"&&action!="ember"&&action!="bloom"){action="idle";until=0;}
        if(!testing&&loop.Interval.TotalMilliseconds!=16)loop.Interval=TimeSpan.FromMilliseconds(16);
    }
    void Clamp(){
        var a=Area;Left=Math.Max(a.Left,Math.Min(Left,a.Right-Width));Top=Math.Max(a.Top,Math.Min(Top,a.Bottom-Height));
    }
    void Save(){
        if(testing)return;
        if(!drag){o.left=Left;o.top=Top;}
        if(o.Save())dirty=false;
    }
    void Home(bool restore){
        var a=sys.Bounds(restore?Forms.Screen.FromPoint(Forms.Cursor.Position):Forms.Screen.PrimaryScreen);
        Left=a.Right-Width-18;Top=a.Bottom-Height;
        Clamp();
        if(restore){o.pass=false;fullscreen=false;Apply();Save();Wake();Say("找到了。");}
    }
    void Apply(){
        bool play=fullscreen&&o.full!=0;
        Topmost=o.pin;Opacity=play?(o.full==2?0:o.fullAlpha):o.alpha;
        sys.Pass(play||o.pass);
        if(play||o.pass)HideBubble();
    }
    void SizeTo(int width){
        double x=Left+Width/2,y=Top+Height;
        Width=o.width=width;Height=Width*432/440;Left=x-Width/2;Top=y-Height;Clamp();HideBubble();
    }
    void Schedule(){nextTalk=Now+o.talk*60*(.85+rng.NextDouble()*.3);restAt=Now+o.rest*60;}
    // Normalized coordinates keep the same hit region at every window size.
    double entered=-1,travel,lastStroke=-10,lastLine=-10,nextHover,contactX,pressedAt;
    bool touched,heldPat;
    Point previous;
    static bool Hair(double x,double y){
        double a=(x-.5)/.305,b=(y-.405)/.352;
        return y<.465&&a*a+b*b<1;
    }
    void ClearTouch(){entered=-1;travel=0;touched=false;}
    void TouchAt(double x,double y,double now,bool held){
        if(!Hair(x,y)){ClearTouch();return;}
        var pt=new Point(x,y);
        if(entered<0){entered=now;previous=pt;travel=0;}
        double distance=(pt-previous).Length;
        previous=pt;travel+=distance;
        if(held&&now-pressedAt<.23)return;
        bool startTouch=!touched&&(held||travel>=.047&&now-entered>=.042||now-entered>.29&&now>=nextHover);
        if(!held&&!touched&&now<nextHover&&travel<.047)return;
        if(startTouch||touched&&(distance>.002||held)){
            if(startTouch||action!="pat"){
                if(action!="pat")Do("pat",1.6);
                else if(until-now<.36)start=now-.65;
                touched=true;
                if(now-lastLine>5&&!bubble.IsVisible){
                    lastLine=now;Say(Pick("嗯……就这样。","再往左边一点。","侦探，您在安慰我吗？","侦探……您也发现那绺翘起来的头发了？"),2.6);
                }
            }
            heldPat|=held;nextHover=now+1.8;lastStroke=now;
            contactX=Math.Max(-1,Math.Min(1,(x-.5)*4.5));
            until=Math.Max(until,now+.86);
        }
    }
    void CheckTouch(double t){
        if(drag||editing||action=="tear"||action=="ember"||action=="bloom"||o.pass||fullscreen&&o.full!=0||!IsMouseOver||
            menu!=null&&menu.IsOpen||action=="sleep"||action=="rest"){
            ClearTouch();return;
        }
        Point at=sys.Mouse();
        TouchAt((at.X-Left)/Width,(at.Y-Top)/Height,t,down);
    }
    static Vector Gaze(double x,double y,double width){
        double radius=Math.Max(75,width*.52);
        return new Vector(10*Math.Tanh(x/radius),7*Math.Tanh(y/(radius*.82)));
    }
    void Press(object sender,MouseButtonEventArgs e){
        if(o.pass||fullscreen&&o.full!=0)return;
        down=true;drag=false;heldPat=false;pressedAt=Now;pressed=sys.Mouse();oldX=Left;oldY=Top;CaptureMouse();
    }
    void MovePet(object sender,MouseEventArgs e){
        if(!down)return;
        Vector v=sys.Mouse()-pressed;if(!drag&&v.Length<5)return;
        if(!drag){ClearTouch();drag=true;manualSleep=false;HideBubble();mouseWig=-1;stage.art.drag.Begin(oldX,oldY,Now);Do("hold",double.PositiveInfinity);}
        Left=oldX+v.X;Top=oldY+v.Y;
    }
    void FinishDrag(){
        down=false;
        if(!drag)return;
        drag=false;Clamp();Save();shakes=Now-lastDrag<3?shakes+1:1;lastDrag=Now;hits=0;
        if(shakes>=4){Do("dizzy");Say("侦探……地板在转。");shakes=0;}
        else Do("land",.46);
    }
    void Release(object sender,MouseButtonEventArgs e){
        if(!down)return;
        bool moved=drag;FinishDrag();ReleaseMouseCapture();if(moved||heldPat)return;
        if(action=="sleep"){Wake();return;}
        if(editing)HideBubble();
        hits=Now-lastClick<.64?hits+1:1;lastClick=Now;
        double y=e.GetPosition(stage).Y/Height;
        if(hits>=3){hits=0;Signature();return;}
        if(hits==2&&y>=.5){Do("listen");Say("嗯？侦探，还有一件事？",2.3);return;}
        if(y<.5){if(action!="pat")Do("pat");else if(until-Now<.36)start=Now-.65;lastStroke=Now;contactX=Math.Max(-1,Math.Min(1,(e.GetPosition(stage).X/Width-.5)*4));until=Now+1.6;lastLine=Now;Say(Pick("侦探，头顶那一绺，怎么梳都会翘起来的。","嗯……再一小会儿。","侦探，您今天也辛苦了。","我以为您要替我掸去灰尘。","侦探……这算是给助手的奖励吗？"));}
        else if(y>.78&&o.desk){Do("eat");Say(Pick("侦探，茶要凉了。","甜点分您一半。","这一杯，算我请您的。"));}
        else {Do(o.outfit==1?Pick("giggle","wave","listen"):"listen");Say(Line(),5.5);}
    }
    void Do(string mode,double seconds=0){
        
        if(mode!="rest"&&mode!="idle")paws=new Paws();
        if(mode!="sleep")manualSleep=false;
        if(seconds==0)switch(mode){
            case "tear":case "bloom":case "ember":seconds=2.85;break;case "wave":seconds=2.05;break;case "pat":seconds=1.6;break;case "giggle":seconds=2.35;break;case "listen":seconds=2.45;break;
            case "eat":seconds=2.68;break;case "pop":seconds=1.6;break;case "serve":seconds=3.15;break;
            case "sleep":seconds=1e8;break;case "dizzy":seconds=2.6;break;default:seconds=2.1;break;}
        start=Now;until=start+seconds;action=mode;nextPaint=0;
    }
    static readonly string[] Looks={"新任助手","魔法一夜","灰姑娘"};
    string Special{get{return new[]{"tear","bloom","ember"}[o.outfit];}}
    void Dress(int n){
        o.outfit=n;stage.art.outfit=n;stage.InvalidateVisual();Save();
        Do(n==0?"listen":Special,2.85);
        Say(new[]{"侦探，披肩上的灰掸干净了。今天……我可以跟您一起去吗？","镜子里的那个人，真的是我吗？侦探，您也过来一点。","侦探，这回请您听完。我要去的地方，我自己选好了。"}[n],6);
    }
    void Wake(){manualSleep=false;Do("wave",1.84);Say(Pick("侦探，您回来了。我睡了多久？","梦里也在抄卷宗……这份工倒是接得很值。","嗯……我在，侦探。"));}
    string Line(){
        if(o.outfit==0)return Pick("侦探，这两份证词，连写错的字都一样。","您先走吧。……等一下，能让我走在您旁边吗？","补丁缝在里面，应该看不出来了吧。","这页纸有压痕。侦探，借我一支铅笔好吗？","侦探，您愿意出多少薪水？我……我得先问清楚。","那位先生说没进过工厂。他怎么知道后门换了锁？","我很擅长听脚步声。您的……我已经认得了。","有件事，我想亲口告诉您。请再给我一点时间。");
        if(o.outfit==1)return Pick("侦探，今天回去时，能绕一小段路吗？有家店的橱窗很亮。","我在镜子前站了好久。店员一定猜到我有多喜欢了。","花束里的这一枝，夹进您的笔记本好不好？","侦探，袖口有点歪。……好了，现在轮到您夸我了。","刚才经过橱窗，我看见我们走在一起的样子了。","等潮水涨起来，我们去看一看吧，侦探。","我能再穿一会儿吗？就到钟响为止。","侦探，今天的第一支舞……我可以自己挑舞伴吗？");
        return Pick("她们都有名字。侦探，请给我一张纸，我一个个写给您。","灰落下来以后，您还认得出我吗，侦探？","钟声响过了。我还有自己的路要走。","侦探，您可以怀疑我。换作是我，也会追问到底。","我记得她们笑起来的声音。炉火再响，也盖不过去。","我想过很多次，该怎样在您面前说出真话。","侦探，今天我会亲自坐到证人席上。","您要查的真相，连同我藏起来的那部分……都在这里了。");
    }
    string TimeLine(){
        int h=DateTime.Now.Hour;
        if(h<5)return Pick("过了午夜，墨水都快干了。侦探，我们也歇一会儿吧。","这页我夹了书签。明天还能接着查，侦探。");
        if(h<11)return Pick("早安，侦探。信件按邮戳排好了。","窗上有雾。我擦出了一小块，刚好能看见您来的路。");
        if(h<14)return Pick("侦探，午饭时间也算在委托里吗？我替您留了份面包。","午安，侦探。您握笔的手也该休息一下了。");
        if(h<18)return Pick("侦探，下午的光线很好，正适合核对笔迹。","茶放在您的左手边。右边要放卷宗，我记得。");
        if(h<22)return Pick("街灯亮了。侦探，今天有空陪我走一小段吗？","侦探，您还在忙吗？那我把灯芯挑亮一点。");
        return Pick("快到午夜了。侦探，今晚最后一页由我来抄吧。","侦探，您明早要是起迟了……我会替您找个体面的理由。");
    }
    static readonly string[,] rules={
        {"新任助手|助手装|旧衣服|旧披肩","first"},{"魔法一夜|新裙子|礼服","second"},{"换上灰姑娘|换灰姑娘|战斗装|白发|灰姑娘装","third"},{"换衣|换一件|换装","dress"},
        {"难过|不开心|不高兴|伤心|累|焦虑|好烦|害怕|失败|孤独|委屈|压力|没考好|抱抱|哭了","comfort"},
        {"几点|时间","clock"},{"晚安|睡觉|困了|打瞌睡","sleep"},{"早安|醒醒|早上好|你好|嗨|hello","wave"},
        {"工厂|工友|沃时|液银|女工","mill"},{"复仇|灰姑娘|水晶鞋|马车|午夜|火焰","ash"},{"舞会|跳舞|舞伴|商场|橱窗|裙子","dance"},{"真相|信任|秘密|骗我|信你|相信你","trust"},{"证据|调查|案件|办案|线索|委托","case"},
        {"咖啡|来一杯|红茶|喝茶","serve"},{"偷笑|笑一笑|笑一个|笑什么|哈哈","giggle"},{"吃|饿|饭|喂|零食|蛋糕|甜点","eat"},{"雨|伞","rain"},{"花束|小花|送花|雏菊|鲜花","flower"},
        {"约定|明天见|等你|再见","promise"},{"喜欢|爱你|想你|约会","like"},{"摸|抱","pat"},
        {"歪头|听我说|听着|在听吗","listen"},{"铃|响|音乐|唱歌","bell"},{"救|help|帮帮|加油","help"},{"转晕|晕","dizzy"},
        {"高数|数学|专转本|考试|学习|复习|背书|做题|刷题","study"},{"打字|工作|上班|写作业","type"},{"厄什栗|ashley|在吗|侦探","name"}
    };
    public static string Match(string s){
        s=s.ToLowerInvariant();
        if(s=="灰姑娘")return "third";
        for(int j=0;j<rules.GetLength(0);j++)foreach(var word in rules[j,0].Split('|'))if(s.Contains(word))return rules[j,1];
        return "idle";
    }
    string topic="";
    void Respond(){
        string s=input.Text.Trim();if(s.Length==0)return;input.Clear();
        paws=new Paws();
        string a=Match(s),line;string last=topic;if(last=="promise"&&a=="promise"&&s.Contains("等"))a="idle";topic=a;
        switch(a){
            case "dress":Dress((o.outfit+1)%Looks.Length);return;
            case "first":Dress(0);return;case "second":Dress(1);return;case "third":Dress(2);return;
            case "comfort":a="listen";line=Pick("侦探，今天换您坐在靠炉火的地方。我听着。","那些事可以一件件告诉我。说累了，我们就安静坐一会儿。","侦探，手给我。……您总是很晚才肯说自己累了。");break;
            case "study":a="help";line=Pick("侦探，先做一道。您讲给我听，我负责找漏掉的条件。","先圈出题目问的那一句。剩下的，我们慢慢来。","专转本的复习也要查漏。侦探，昨天那道错题，还记得吗？");break;
            case "clock":a="idle";line=DateTime.Now.ToString("HH:mm")+"。侦探，我替您对过表了。";break;
            case "mill":a=o.outfit==2?"ember":"tear";line=Pick("侦探，那些女工里，有人一边做活一边哼歌。我还记得那个调子。","卷宗上写着一个数。我想请您在旁边，再写下她们每个人的名字。","一提起液银，我就想起她们的手。侦探，请您继续查下去。");break;
            case "ash":a="ember";line=Pick("侦探，我知道那把火会烧向哪里。请让我自己作决定。","水晶鞋……侦探，您还记得我试穿时的样子吗？","我等过好久的钟声。后来，我决定自己走出那扇门。");break;
            case "dance":a="bloom";line="侦探，可以请您陪我跳一支舞吗？我会小心您的鞋。";break;
            case "case":a="listen";line=Pick("侦探，口供里提到下雨，可那封信连墨迹都没洇开。","失物找到了？那我还有一个疑问。报案的人怎么知道它在哪儿？");break;
            case "trust":a="listen";line="侦探，我确实瞒过您一些事。您还愿意听我从头讲吗？";break;
            case "rain":a="idle";line="侦探，伞往您那边挪一点吧。这件旧披肩，淋过很多次雨了。";break;
            case "promise":a="flower";line="侦探，明天还在这里见，好吗？";break;
            case "like":a="giggle";line=Pick("我想等到能坦然站在您身旁的时候，再亲口告诉您。侦探，您猜得到吗？","侦探，我分得清感激和喜欢。……刚才那句，您能再说一次吗？");break;
            case "name":a="wave";line="我在，侦探。您叫我名字的声音，我认得。";break;
            case "flower":line="送我的？侦探，我可以把它夹在今天的日记里吗？";break;
            case "eat":line=Pick("侦探，我们把面包分一分吧。","您也饿了吗？我特意多留了一份。");break;
            case "pat":line="侦探……您总是能把我刚理好的头发弄乱。";break;
            case "sleep":line="晚安，侦探。明天的第一封信，我们一起拆吧。";manualSleep=true;break;
            case "wave":line="您好，侦探。今天也请多关照。";break;
            case "listen":line="嗯，侦探，我在听。";break;case "giggle":line="侦探，您刚才那副一本正经的样子……";break;
            case "serve":line="侦探，小心烫。我把杯柄转向您了。";break;case "bell":line="侦探，门铃响了。新的委托？";break;
            case "help":line="侦探，我替您守着这一页。";break;case "dizzy":line="怎么……有两位侦探？";break;
            case "type":line="侦探，请慢一点说，我来做笔录。";break;
            default:
                if(last=="promise"&&(s.Contains("会")||s.Contains("好")||s.Contains("等")))line=s.Contains("不")?"这样啊。那我会留一张字条。":"说好了，侦探。明天见。";
                else if(last=="trust"&&(s.Contains("愿意")||s.Contains("好")||s.Contains("听")))line="那就从工厂说起吧，侦探。从我第一次发现名单上少了一个名字的那天。";
                else if(last=="dance"&&(s.Contains("好")||s.Contains("愿意")||s.Contains("可以"))&&!s.Contains("不"))line="我把手交给您了，侦探。第一步……往左？";
                else line=Pick("我记下了，侦探。还有别的细节吗？","侦探，您是怎么想的？","请继续说，我听着。","嗯……给我一点时间想想，侦探。");
                break;
        }
        Do(a);Say(line,6);
    }
    void Signature(){
        Do(Special,2.85);
        Say(new[]{"眼睛里进了点灰……侦探，手帕借我一下好吗？","侦探，您看！星光好像也跟着我一起转了。","侦探，别靠得太近。这一点火，我还握得住。"}[o.outfit]);
    }

    void BubbleInit(){
        bubble=new Window{Title="厄什栗",Owner=this,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,
            Background=Brushes.Transparent,ShowActivated=false,ShowInTaskbar=false,SizeToContent=SizeToContent.WidthAndHeight,Topmost=o.pin};
        var border=new Border{Background=Brushes.GhostWhite,BorderBrush=new SolidColorBrush(Color.FromRgb(57,64,97)),BorderThickness=new Thickness(1.6),CornerRadius=new CornerRadius(16),Padding=new Thickness(13,10,13,10)};
        var box=new StackPanel();var row=new DockPanel();
        text=new TextBlock{Foreground=new SolidColorBrush(Color.FromRgb(40,43,67)),FontFamily=new FontFamily("Microsoft YaHei UI"),MaxWidth=208,TextWrapping=TextWrapping.Wrap,FontSize=14,LineHeight=22,VerticalAlignment=VerticalAlignment.Center};
        reply=new Button{Content=" 回复 ",Padding=new Thickness(3,4,3,4),Margin=new Thickness(10,0,0,0),Background=new SolidColorBrush(Color.FromRgb(219,230,250)),BorderThickness=new Thickness(0),Cursor=Cursors.Hand};
        reply.Click+=delegate{if(editing)HideBubble();else Chat();};
        DockPanel.SetDock(reply,Dock.Right);row.Children.Add(reply);row.Children.Add(text);box.Children.Add(row);
        input=new TextBox{Width=234,MaxLength=128,FontSize=14,Margin=new Thickness(0,9,0,0),Padding=new Thickness(5),Visibility=Visibility.Collapsed};
        input.KeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Enter){Respond();e.Handled=true;}};
        bubble.PreviewKeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Escape)HideBubble();};
        var entry=new DockPanel();
        send=new Button{Content="发送",Padding=new Thickness(9,4,9,4),Margin=new Thickness(7,9,0,0),Background=new SolidColorBrush(Color.FromRgb(219,230,250)),BorderThickness=new Thickness(0),Cursor=Cursors.Hand,Visibility=Visibility.Collapsed};
        send.Click+=delegate{Respond();input.Focus();};
        input.Width=196;input.MaxLength=144;
        DockPanel.SetDock(send,Dock.Right);entry.Children.Add(send);entry.Children.Add(input);box.Children.Add(entry);border.Child=box;bubble.Content=border;
        border.MouseRightButtonUp+=delegate{HideBubble();};
        bubble.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){if(!closing){e.Cancel=true;HideBubble();}};
        bubble.Deactivated+=delegate{if(editing&&!closing){editing=false;hideAt=Now+.35;}};
    }
    void HideBubble(){topic="";editing=false;if(bubble!=null){bubble.Hide();input.Clear();}}
    void Chat(){
        if(o.pass||fullscreen&&o.full!=0)return;
        editing=true;Say("侦探，想谈谈「线索」「舞会」或「约定」吗？");bubble.Activate();input.Focus();Keyboard.Focus(input);
    }
    void Say(string message,double duration=4.5){
        if((o.pass||fullscreen&&o.full!=0)&&action!="rest")return;
        text.Text=message;hideAt=Now+duration;
        reply.Visibility=action=="rest"?Visibility.Collapsed:Visibility.Visible;
        reply.Content=editing?"  ×  ":" 回复 ";
        send.Visibility=editing?Visibility.Visible:Visibility.Collapsed;
        input.Visibility=editing?Visibility.Visible:Visibility.Collapsed;
        bubble.Topmost=o.pin;bubble.Opacity=action=="rest"?o.fullAlpha:1;
        bubble.ContentRendered-=PositionBubble;bubble.ContentRendered+=PositionBubble;
        if(!bubble.IsVisible){bubble.Left=Left;bubble.Top=Top;bubble.Show();}
        bubble.UpdateLayout();PositionBubble(null,null);
        if(bubble.IsVisible){
            IntPtr h=new WindowInteropHelper(bubble).Handle;
            if(h!=IntPtr.Zero){var bsys=sys;var hold=bsys.handle;bsys.handle=h;bsys.Pass(action=="rest");bsys.handle=hold;}
        }
    }
    void PositionBubble(object sender,EventArgs e){
        if(!bubble.IsVisible)return;
        var a=Area;double w=bubble.ActualWidth,h=bubble.ActualHeight;
        double y=Top+Height*.04-h;
        if(y<a.Top)y=Top+Height+2;
        bubble.Left=Math.Max(a.Left,Math.Min(Left+(Width-w)/2,a.Right-w));bubble.Top=Math.Max(a.Top,Math.Min(y,a.Bottom-h));
    }
    void Tick(object sender,EventArgs e){
        double t=Now;
        if(t>nextCheck){
            nextCheck=t+.72;
            bool full=sys.Full(Screen);
            if(full!=fullscreen&&!Busy){
                fullscreen=full;restAt=t+o.rest*60;
                if(fullscreen&&o.full!=0){Do("idle",.1);}
                Apply();
            }
            if(!drag)Clamp();
            if(!Busy&&(!fullscreen||o.full==0)){
                double idle=sys.Inactive();
                if(o.sleep>0&&idle>=60*o.sleep&&action=="idle"){HideBubble();Do("sleep");}
                else if(action=="sleep"&&!manualSleep&&idle<1.5)Wake();
                if(action=="idle"&&idle<180&&!IsMouseOver&&!paws.Live(t)&&!bubble.IsVisible){
                    if(o.talk>0&&t>=nextTalk){Say(rng.Next(2)==0?TimeLine():Line(),6);Schedule();}
                    else if(o.auto&&t>=nextAuto){Do(Pick("eat","wave","serve","giggle","flower","listen","bell",Special,Special,Special));nextAuto=t+rng.Next(41,79);}
                }
            }else if(fullscreen&&o.full==1&&o.rest>0&&t>=restAt&&!o.pass&&sys.Inactive()>.8){
                Do("rest",4);Say(Pick("眨眨眼。轮到你了。","伸个懒腰。","喝一口水吧。","看看远处。"),4);restAt=t+60*o.rest;
            }
        }
        if(t>nextSave){if(dirty)Save();nextSave=t+10;}
        if(o.stats||o.linkEnabled&&o.sync)sys.PollPads(t);
        if(bubble.IsVisible&&!editing&&t>=hideAt&&!bubble.IsMouseOver)HideBubble();
        if(t>=until){action="idle";until=0;}
        if(!testing)CheckTouch(t);
        bool moving=paws.Live(t);
        bool transition=stage.mode!=action||t<stage.art.motion.activeUntil||t-blinkAt<.26||t>=nextBlink;
        bool active=transition||moving||drag||action!="idle"&&action!="sleep";
        if(!testing){
            int ms=active?16:action=="sleep"?50:o.follow||IsMouseOver?24:40;
            if(loop.Interval.TotalMilliseconds!=ms)loop.Interval=TimeSpan.FromMilliseconds(ms);
        }
        if(fullscreen&&o.full==2)return;
        if(drag||action=="land")stage.art.drag.Step(Left,Top,t,Width,drag);
        if(!active&&t<nextPaint&&!IsMouseOver&&!paws.Live(t)&&mouseWig<t&&t<nextBlink&&t-blinkAt>.24)return;
        nextPaint=t+(action=="sleep"?.049:o.follow?.021:.039);
        if(t>=nextBlink){blinkAt=t;nextBlink=t+(rng.NextDouble()<.105?.31:2.9+rng.NextDouble()*3.5);}
        double dx=0,dy=0;
        if(o.follow&&action!="sleep"){
            Point pt=sys.Mouse();Vector gaze=Gaze(pt.X-Left-Width*.5,pt.Y-Top-Height*.49,Width);
            dx=gaze.X;dy=gaze.Y;
        }
        stage.dx=dx;stage.dy=dy;
        stage.art.touch+=((t-lastStroke<.55?contactX:0)-stage.art.touch)*.24;
        stage.blink=o.blink&&t-blinkAt<.12;stage.desk=o.desk;
        stage.live=moving&&(action=="idle"||action=="rest")?paws:null;
        if(stage.live!=null)paws.Step(t);
        stage.mode=stage.live!=null?"type":action;
        stage.t=t;stage.p=until>start?Math.Min(1,(t-start)/(until-start)):0;
        if(action=="pat")stage.p=Math.Min(1,Math.Min((t-start)/1.6,.56)+Math.Max(0,.44-(until-t)/1.6));
        stage.wig=t<mouseWig?Math.Sin((mouseWig-t)*38)*(mouseWig-t)*50:0;
        stage.InvalidateVisual();
    }
    Item Add(ItemsControl root,string title,Action act=null,bool check=false){
        var item=new Item{Header=title,IsChecked=check,Padding=new Thickness(8,5,10,5)};
        if(act!=null)item.Click+=delegate{act();Save();};
        root.Items.Add(item);return item;
    }
    void Options(ItemsControl root,string title,int current,int[] options,Action<int> set,string suffix){
        var sub=Add(root,title);
        foreach(int i in options){int v=i;Add(sub,v==0?"关闭":v+suffix,delegate{set(v);Schedule();Apply();},v==current);}
    }
    void Sync(int option){
        bool keys=option==0?!o.typingSync:o.typingSync;
        bool clicks=option==1?!o.clickSync:o.clickSync;
        bool count=option==2?!o.stats:o.stats;
        bool master=option==3?!o.linkEnabled:o.linkEnabled;
        bool wiggle=option==4?!o.sync:o.sync;
        if(!Connect(master,keys,clicks,wiggle,count)){MessageBox.Show("系统未能切换输入联动。设置保持原样。");return;}
        o.typingSync=keys;o.clickSync=clicks;o.stats=count;o.linkEnabled=master;o.sync=wiggle;
        if(option!=2){paws=new Paws();mouseWig=-1;nextPaint=0;}
    }
    void OpenMenu(){
        if(closing||down||menu!=null&&menu.IsOpen)return;
        if(editing)HideBubble();
        menu=new Menu{FontFamily=new FontFamily("Microsoft YaHei UI"),FontSize=14,Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint};
        var title=Add(menu,"厄什栗   /   "+Mood);title.IsEnabled=false;
        Add(menu,"说句话…",delegate{Dispatcher.BeginInvoke((Action)Chat,DispatcherPriority.ApplicationIdle);}).IsEnabled=!o.pass&&!(fullscreen&&o.full!=0);
        var looks=Add(menu,"换装  ·  "+Looks[o.outfit]);
        for(int i=0;i<Looks.Length;i++){int n=i;Add(looks,Looks[i],delegate{Dress(n);},i==o.outfit);}
        Add(menu,new[]{"拭去眼泪","星光邀舞","掌心余火"}[o.outfit],Signature);
        var fun=Add(menu,"和厄什栗互动");
        string[,] acts={{"摸摸头","pat","侦探，您轻一点。"},{"歪头听你说","listen","侦探，我在听。"},{"送花","flower","侦探，这一枝给您。"},{"喝茶","eat","今天的茶，闻起来有花香。"},{"摇手铃","bell","侦探，有客人来了。"},{"掩嘴偷笑","giggle","您的脸上……沾到墨水了。"},{"递给你热茶","serve","侦探，茶还热着。"},{"举加油牌","help","侦探，我陪您一起。"},{"原地转晕","dizzy","侦探，扶我一下……"},{"打字机记笔录","type","侦探，这份笔录交给我吧。"},{"打招呼","wave","早就看见您了，侦探。"},{"星火","pop","侦探，您看见那道光了吗？"}};
        for(int i=0;i<acts.GetLength(0);i++){int n=i;Add(fun,acts[n,0],delegate{Do(acts[n,1]);Say(acts[n,2]);});}
        Add(fun,action=="sleep"?"叫醒她":"趴下睡觉",delegate{if(action=="sleep")Wake();else{HideBubble();manualSleep=true;Do("sleep");}});
        Add(menu,"坐在小桌后",delegate{o.desk=!o.desk;},o.desk);
        var active=Add(menu,"日常互动");
        Add(active,"目光跟随",delegate{o.follow=!o.follow;},o.follow);
        Add(active,"眨眼",delegate{o.blink=!o.blink;},o.blink);
        Add(active,"随机小动作",delegate{o.auto=!o.auto;},o.auto);
        Options(active,"闲置睡觉",o.sleep,new int[]{0,1,5,15,30},delegate(int i){o.sleep=i;if(i==0&&action=="sleep")Wake();}," 分钟");
        Options(active,"主动搭话",o.talk,new int[]{0,5,20,45,90},delegate(int i){o.talk=i;}," 分钟");
        var stats=Add(menu,"跟打与统计");
        Add(stats,"键鼠联动总开关",delegate{Sync(3);},o.linkEnabled);
        Add(stats,"打字机 · 一键一敲",delegate{Sync(0);},o.typingSync).IsEnabled=o.linkEnabled;
        Add(stats,"鼠标 · 一点一按",delegate{Sync(1);},o.clickSync).IsEnabled=o.linkEnabled;
        Add(stats,"鼠标或手柄轻晃发梢",delegate{Sync(4);},o.sync).IsEnabled=o.linkEnabled;
        stats.Items.Add(new Separator());
        Add(stats,"统计按下次数",delegate{Sync(2);},o.stats);
        o.CheckDay();
        Add(stats,"今日    键盘 "+o.keys+"  鼠标 "+o.clicks+"  手柄 "+o.pads).IsEnabled=false;
        Add(stats,"累计    键盘 "+o.allKeys+"  鼠标 "+o.allClicks+"  手柄 "+o.allPads).IsEnabled=false;
        Add(stats,"只在本机计数，不保存输入内容").IsEnabled=false;
        Add(stats,"清空统计…",delegate{if(MessageBox.Show("清空今日和累计次数？","厄什栗",MessageBoxButton.YesNo)==MessageBoxResult.Yes)o.Reset();});
        var view=Add(menu,"显示与位置");
        Options(view,"大小",(int)o.width,new int[]{160,200,252,310,385,470},SizeTo,"");
        Options(view,"不透明度",(int)(o.alpha*100),new int[]{25,50,75,90,100},delegate(int v){o.alpha=v/100.0;},"%");
        Add(view,"始终置顶",delegate{o.pin=!o.pin;Apply();},o.pin);
        Add(view,"记住位置",delegate{o.remember=!o.remember;},o.remember);
        Add(view,"鼠标穿透（托盘恢复）",delegate{o.pass=!o.pass;Apply();},o.pass);
        var full=Add(menu,"全屏设置");
        for(int i=0;i<3;i++){int v=i;Add(full,new string[]{"保持普通状态","半透明穿透","自动隐藏"}[i],delegate{o.full=v;Apply();},o.full==v);}
        Options(full,"全屏不透明度",(int)(o.fullAlpha*100),new int[]{10,25,50,75,100},delegate(int v){o.fullAlpha=v/100.0;},"%");
        Options(full,"休息提醒",o.rest,new int[]{0,10,20,30,45,60},delegate(int v){o.rest=v;}," 分钟");
        Add(menu,"移到鼠标所在屏幕",delegate{Home(true);});
        bool startup=sys.StartEnabled();
        Add(menu,"开机自启",delegate{try{sys.SetStartup(!startup);}catch{MessageBox.Show("当前系统未允许设置登录启动。");}},startup);
        menu.Items.Add(new Separator());
        Add(menu,"退出厄什栗",delegate{Close();});
        menu.IsOpen=true;
    }
    public void Test(){
        if(!testing)return;
        try{
            int n=0;foreach(string word in new string[]{"灰姑娘","魔法一夜","新任助手"}){Chat();input.Text=word;Respond();if(stage.art.outfit!=o.outfit||o.outfit!=new int[]{2,1,0}[n++])throw new Exception("dress");HideBubble();}
            Chat();input.Text="约定";Respond();input.Text="我会等你";Respond();if(!text.Text.Contains("说好了"))throw new Exception("promise");HideBubble();
            if(o.outfit!=0||Match("工厂")!="mill"||Match("高数")!="study")throw new Exception("words");
            if(tray==null||tray.Icon==null||!tray.Visible)throw new Exception("tray");
            OpenMenu();if(menu.Items.Count<10)throw new Exception("menu");menu.IsOpen=false;
            Chat();input.Text="饿了";Respond();if(action!="eat")throw new Exception("chat");HideBubble();
            if(!new FileInfo(Forms.Application.ExecutablePath).Exists)throw new Exception("path");
            SizeTo(160);SizeTo(385);SizeTo(252);o.pass=true;Apply();o.pass=false;Apply();
            if(Match("来杯咖啡")!="serve"||Match("偷笑")!="giggle"||Match("晚安")!="sleep")throw new Exception("match");
            if(!o.typingSync||!o.clickSync||o.linkEnabled||o.stats||o.sync)throw new Exception("defaults");
            Sync(3);sys.Edge(42,true);sys.Edge(42,true);sys.Edge(42,false);Tick(null,null);
            if(stage.mode!="type"||o.allKeys!=0||action!="idle")throw new Exception("typing");
            for(int i=0;i<120;i++)paws.Step(Now+i*.016);
            if(paws.keyHits!=1||paws.Live(Now+2))throw new Exception("held repeat");
            sys.onInput(1);double at=Now;for(int f=0;f<15;f++){paws.Step(at+.016*f);if(paws.click>0&&paws.reach<.99)throw new Exception("mouse reach");}if(paws.clicks!=1)throw new Exception("click");
            Sync(3);sys.onInput(0);sys.onInput(1);Tick(null,null);
            if(stage.mode=="type"||paws.Live(Now))throw new Exception("master off");
            Sync(3);Sync(0);sys.onInput(0);if(paws.Live(Now))throw new Exception("keyboard off");
            sys.onInput(1);if(!paws.Live(Now))throw new Exception("mouse on");
            Sync(0);Sync(1);sys.onInput(1);if(paws.Live(Now))throw new Exception("mouse off");
            Sync(1);Sync(2);sys.Edge(8,true);sys.Edge(8,true);sys.Edge(8,false);sys.onInput(1);sys.onInput(2);
            if(o.allKeys!=1||o.allClicks!=1||o.allPads!=1)throw new Exception("repeat");
            foreach(int spacing in new int[]{1,3,7,19,40}){
                Paws sim=new Paws();int k=0,c=0;
                for(int i=0;i<240;i++){
                    if(i%spacing==0){sim.Key(i*.016);k++;}
                    if(i%9==0){sim.Click(i*.016);c++;}
                    sim.Step(i*.016);
                }
                for(int j=240;j<1100;j++)sim.Step(j*.016);
                if(sim.keyHits!=k||sim.clicks!=c||sim.Live(18))throw new Exception("rhythm "+spacing);
            }
            Sync(2);paws=new Paws();o.day="2000-01-01";o.CheckDay();
            if(o.keys!=0||o.clicks!=0||o.pads!=0||o.allKeys!=1||o.allPads!=1||o.allClicks!=1)throw new Exception("counts");
            fullscreen=true;o.full=2;Apply();if(Opacity!=0)throw new Exception("hide");
            o.full=1;Apply();if(Opacity!=.5)throw new Exception("alpha");fullscreen=false;Apply();
            var gaze=Gaze(-150,120,252);
            if(gaze.X>=-7||gaze.Y<=4||!Hair(.5,.24)||Hair(.5,.61))throw new Exception("gaze");
            ClearTouch();Do("idle");TouchAt(.36,.25,Now,false);TouchAt(.59,.25,Now+.12,false);
            if(action!="pat"||!touched||contactX<=0)throw new Exception("touch");
            ClearTouch();Do("idle");pressedAt=Now;TouchAt(.51,.22,Now+.32,true);
            if(action!="pat"||!heldPat)throw new Exception("press hold");ClearTouch();HideBubble();
            var motion=stage.art.drag;motion.Begin(0,0,0);motion.Step(48,-24,.04,252,true);
            if(motion.X<=0||motion.Y>=0||motion.X>1)throw new Exception("drag direction");
            motion.Step(48,-24,.65,252,true);if(Math.Abs(motion.X)>.001)throw new Exception("still");
            motion.Step(0,0,.69,252,true);motion.Step(0,0,1.03,252,false);
            if(Math.Abs(motion.X)>.002)throw new Exception("release");
            foreach(string act in "idle listen flower hold dizzy bell pat pop eat serve type help wave giggle sleep land tear bloom ember".Split(' ')){
                Do(act);Tick(null,null);stage.UpdateLayout();
            }
            File.WriteAllText("test.log","PASS: cursor gaze, touch, tea and giggle, drag direction, idle hold, release, wardrobe and dialogue, one stroke per down, held-key filtering, simultaneous mouse and keys, burst cadence, master and separate toggles, startup, tray icon, resize, menu, bubble, chat, daily totals, fullscreen modes, actions");
        }catch(Exception ex){File.WriteAllText("test.log",ex.ToString());}
        Close();
    }
    [STAThread] public static void Main(string[] args){
        bool test=args.Length>0&&args[0]=="--selftest";
        bool first;
        using(var gate=new Mutex(true,@"Local\AshleyPetV1"+(test?"Test":""),out first)){
            if(!first){MessageBox.Show("厄什栗已经在桌面了。双击右下角托盘里的厄什栗图标，可以把它叫回来。");return;}
            try{
                var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
                var pet=new Pet(test);
                if(test)pet.Loaded+=delegate{pet.Dispatcher.BeginInvoke((Action)pet.Test,DispatcherPriority.ApplicationIdle);};
                app.Run(pet);
            }catch(Exception ex){
                if(test)File.WriteAllText("test.log",ex.ToString());else MessageBox.Show("厄什栗遇到了问题。\n"+ex.Message,"Ashley");
            }
        }
    }
}
}
