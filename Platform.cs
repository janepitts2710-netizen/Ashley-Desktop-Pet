using System;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Xml.Serialization;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using Microsoft.Win32;
using Forms=System.Windows.Forms;

namespace Ashley {
public class Pref {
    public double left=double.NaN,top=double.NaN,width=252,alpha=1,fullAlpha=.5;
    public bool desk=false,auto=true,follow=true,stats=false,typingSync=true,clickSync=true,linkEnabled=false,sync=false,pass=false,pin=true,remember=true,blink=true;
    public int outfit=0;
    public int sleep=5,talk=20,full=1,rest=20;
    public string day="";
    public long keys,clicks,pads,allKeys,allClicks,allPads;
    public void CheckDay(){
        string today=DateTime.Today.ToString("yyyy-MM-dd");
        if(day!=today){day=today;keys=clicks=pads=0;}
    }
    public void Count(int type){
        CheckDay();
        if(type==0){keys++;allKeys++;}else if(type==1){clicks++;allClicks++;}else {pads++;allPads++;}
    }
    public void Reset(){keys=clicks=pads=allKeys=allClicks=allPads=0;}
    static string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AshleyPet");
    static string file=Path.Combine(dir,"options.xml");
    public static Pref Load(){
        try{using(var stream=File.OpenRead(file)){
            var o=(Pref)new XmlSerializer(typeof(Pref)).Deserialize(stream);
            if(!(o.width>=130&&o.width<=650&&o.alpha>=.15&&o.alpha<=1&&o.fullAlpha>=.1&&o.fullAlpha<=1))return new Pref();
            if(o.outfit<0||o.outfit>2)o.outfit=0;
            o.CheckDay();return o;
        }}catch{return new Pref();}
    }
    public bool Save(){
        try{
            Directory.CreateDirectory(dir);
            if(!remember){left=top=double.NaN;}
            using(var stream=File.Create(file+".tmp"))new XmlSerializer(typeof(Pref)).Serialize(stream,this);
            if(File.Exists(file))File.Replace(file+".tmp",file,null);else File.Move(file+".tmp",file);
            return true;
        }catch{return false;}
    }
}
class Platform {
    public IntPtr handle;
    public double dpi=1;
    [StructLayout(LayoutKind.Sequential)]struct Area{public int left,top,right,bottom;}
    [StructLayout(LayoutKind.Sequential)]struct Last{public uint size,tick;}
    [StructLayout(LayoutKind.Sequential)]struct Device{public ushort page,usage;public uint flags;public IntPtr window;}
    [StructLayout(LayoutKind.Sequential)]struct Pad{public uint seq;public ushort buttons;public byte lt,rt;public short lx,ly,rx,ry;}
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Area a);
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref Last t);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,System.Text.StringBuilder s,int count);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int GetStyle(IntPtr h,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int SetStyle(IntPtr h,int index,int style);
    [DllImport("user32.dll")]static extern bool RegisterRawInputDevices(Device[] d,uint n,uint size);
    [DllImport("user32.dll")]static extern uint GetRawInputData(IntPtr h,uint cmd,IntPtr data,ref uint size,uint header);
    [DllImport("xinput1_4.dll")]static extern uint XInputGetState(uint index,out Pad p);
    public void Pass(bool on){
        int style=GetStyle(handle,-20)|0x80;
        SetStyle(handle,-20,on?style|0x20:style&~0x20);
    }
    public Rect Bounds(Forms.Screen s){
        var b=s.WorkingArea;return new Rect(b.Left/dpi,b.Top/dpi,b.Width/dpi,b.Height/dpi);
    }
    public Forms.Screen ScreenAt(double x,double y){return Forms.Screen.FromPoint(new System.Drawing.Point((int)(x*dpi),(int)(y*dpi)));}
    public Point Mouse(){var c=Forms.Cursor.Position;return new Point(c.X/dpi,c.Y/dpi);}
    public double Inactive(){Last t=new Last{size=8};return GetLastInputInfo(ref t)?unchecked((uint)Environment.TickCount-t.tick)/1000.0:0;}
    public bool Full(Forms.Screen screen){
        IntPtr f=GetForegroundWindow();Area a;
        if(f==IntPtr.Zero||f==handle||f==GetShellWindow()||!GetWindowRect(f,out a))return false;
        var r=screen.Bounds;
        if(a.left>r.Left+1||a.top>r.Top+1||a.right<r.Right-1||a.bottom<r.Bottom-1)return false;
        var buf=new System.Text.StringBuilder(80);GetClassName(f,buf,80);
        return buf.ToString()!="WorkerW"&&buf.ToString()!="Progman"&&buf.ToString()!="Shell_TrayWnd";
    }
    const string key=@"Software\Microsoft\Windows\CurrentVersion\Run",value="AshleyPet";
    public bool StartEnabled(){
        try{using(var k=Registry.CurrentUser.OpenSubKey(key))return k!=null&&(string)k.GetValue(value)=="\""+Forms.Application.ExecutablePath+"\"";}catch{return false;}
    }
    public void SetStartup(bool on){
        using(var k=Registry.CurrentUser.CreateSubKey(key)){
            if(on)k.SetValue(value,"\""+Forms.Application.ExecutablePath+"\"");else k.DeleteValue(value,false);
        }
    }
    // Optional counters. Only down edges are counted. No text conversion or event log.
    public Action<int> onInput;
    bool active=false,keyboardActive=false,pointerActive=false;
    bool[] held=new bool[1024];
    uint[] was=new uint[4];
    double[] nextProbe=new double[4];
    IntPtr buffer=Marshal.AllocHGlobal(96);
    public bool Listen(bool keys,bool pointer,bool counts){
        bool k=keys||counts,m=pointer||counts;
        var devices=new List<Device>();
        if(k!=keyboardActive)devices.Add(new Device{page=1,usage=6,flags=k?256u:1u,window=k?handle:IntPtr.Zero});
        if(m!=pointerActive)devices.Add(new Device{page=1,usage=2,flags=m?256u:1u,window=m?handle:IntPtr.Zero});
        if(devices.Count>0&&!RegisterRawInputDevices(devices.ToArray(),(uint)devices.Count,(uint)Marshal.SizeOf(typeof(Device))))return false;
        keyboardActive=k;pointerActive=m;active=k||m;
        if(!k)Array.Clear(held,0,held.Length);

        if(!m)Array.Clear(was,0,4);
        return true;
    }
    public void Close(){Listen(false,false,false);Marshal.FreeHGlobal(buffer);buffer=IntPtr.Zero;}
    public IntPtr Hook(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
        if(msg!=255||!active||buffer==IntPtr.Zero)return IntPtr.Zero;
        uint len=96;int header=8+IntPtr.Size*2;
        if(GetRawInputData(l,0x10000003,buffer,ref len,(uint)header)==uint.MaxValue||len<header+8)return IntPtr.Zero;
        int kind=Marshal.ReadInt32(buffer);
        if(kind==1&&keyboardActive){
            int flags=Marshal.ReadInt16(buffer,header+2);
            
            int slot=(Marshal.ReadInt16(buffer,header)&255)+((flags&6)<<7);
            Edge(slot,(flags&1)==0);
        }else if(kind==0&&pointerActive){
            int down=Marshal.ReadInt16(buffer,header+4)&0x155;
            while(down!=0){onInput(1);down&=down-1;}
        }
        return IntPtr.Zero;
    }
    public void Edge(int slot,bool pressed){
        bool fresh=pressed&&!held[slot];held[slot]=pressed;
        if(fresh)onInput(0);
    }
    public void PollPads(double now){
        if(!pointerActive)return;
        for(uint i=0;i<4;i++){
            if(nextProbe[i]>now)continue;
            Pad p;
            if(XInputGetState(i,out p)!=0){was[i]=0;nextProbe[i]=now+3;continue;}
            uint v=(uint)p.buttons|(p.lt>30?65536u:0)|(p.rt>30?131072u:0);
            uint fresh=v&~was[i];was[i]=v;
            while(fresh!=0){onInput(2);fresh&=fresh-1;}
        }
    }
}
}
