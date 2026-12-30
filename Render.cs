using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Collections.Generic;
namespace Ashley{
class Render{
 static Art a=new Art();
 static List<Color> colors=new List<Color>();
 static Dictionary<int,byte> lookup=new Dictionary<int,byte>();
 static BitmapPalette palette;
 static BitmapSource Quant(BitmapSource image,int n){
   if(palette==null){
    // Use the actual portrait colours for the GIF. Reserve accent colours for hands and effects.
    foreach(string hex in "F6EEE9 EBDDDC 2D1C31 FFF1E9 F8CABF FFD363 FFFFFF EE9EAC FFC0CE E86D88 F58E94 38273F FF9FA8 F6C16D D5988C FF96AC".Split(' '))
        colors.Add((Color)ColorConverter.ConvertFromString("#"+hex));
    foreach(Color c in new BitmapPalette(image,240).Colors)colors.Add(c);
    palette=new BitmapPalette(colors);
   }
   var pixels=new int[n*n];image.CopyPixels(pixels,n*4,0);var ix=new byte[n*n];
   for(int i=0;i<pixels.Length;i++){
    int v=pixels[i];byte idx;
    if(!lookup.TryGetValue(v,out idx)){
     int best=int.MaxValue;idx=0;
     for(int j=0;j<colors.Count;j++){
      var c=colors[j];int r=((v>>16)&255)-c.R,g=((v>>8)&255)-c.G,b=(v&255)-c.B;
      int d=r*r+g*g+b*b;if(d<best){best=d;idx=(byte)j;if(d==0)break;}
     }lookup[v]=idx;
    }
    ix[i]=idx;
   }
   return BitmapSource.Create(n,n,96,96,PixelFormats.Indexed8,palette,ix,n);
 }
 static BitmapSource Paint(string m,double t,double p,bool desk,int size,bool bg,Paws hands=null){
  var v=new DrawingVisual();RenderOptions.SetBitmapScalingMode(v,BitmapScalingMode.HighQuality);
  using(var dc=v.RenderOpen()){
   dc.PushTransform(new ScaleTransform(size/440.0,size/440.0));
   if(bg){
    dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(246,238,233)),null,new Rect(0,0,440,440));
    dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(235,221,220)),null,new Point(230,428),640,123);
   }
   a.Draw(dc,m,t,p,desk,3*Math.Sin(t*1.68),1.5*Math.Sin(t*1.3),(t%3.63)>.65&&(t%3.63)<.76,0,hands);
  }
  var b=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32); b.Render(v);return b;
 }
 static byte[] Png(BitmapSource b){var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(b));using(var ms=new MemoryStream()){enc.Save(ms);return ms.ToArray();}}
 static void Icon(){
  byte[] png=Png(Paint("idle",0,0,false,256,false));
  using(var w=new BinaryWriter(File.Create("Ashley.ico"))){w.Write((short)0);w.Write((short)1);w.Write((short)1);w.Write(0);w.Write((short)1);w.Write((short)32);w.Write(png.Length);w.Write(22);w.Write(png);}
 }
 static BitmapSource Frame(string mode,double seconds,double phase,double dx,double dy,int n,bool desk,bool cursor=false,double x=0,double y=0){
  var visual=new DrawingVisual();RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
  using(var dc=visual.RenderOpen()){
   dc.PushTransform(new ScaleTransform(n/440.0,n/440.0));
   dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(246,238,233)),null,new Rect(0,0,440,440));
   dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(235,221,220)),null,new Point(230,450),615,108);
   a.Draw(dc,mode,seconds,phase,desk,dx,dy,false,0);
   if(cursor){
    dc.PushTransform(new TranslateTransform(x,y));
    dc.DrawGeometry(Brushes.White,new Pen(Brushes.Black,1.7),Geometry.Parse("M0 0 L0 23 L5 18 L10 28 L14 26 L9 16 L19 16Z"));dc.Pop();
   }
   dc.Pop();
  }
  var bitmap=new RenderTargetBitmap(n,n,96,96,PixelFormats.Pbgra32);bitmap.Render(visual);return bitmap;
 }
 static bool IsRuby(int c){int r=c>>16&255,g=c>>8&255,b=c&255;return r>86 && r-g>47 && b-g>12 && r-b>12 && g<167;}
 static Point[] Centers(double dx,double dy){
  a=new Art{outfit=a.outfit};var frame=Frame("idle",0,0,dx,dy,440,false);
  int[] pixels=new int[440*440];frame.CopyPixels(pixels,1760,0);
  var result=new Point[2];
  for(int eye=0;eye<2;eye++){
   int count=0;double x=0,y=0;
   for(int j=198;j<=248;j++)for(int i=eye==0?102:220;i<(eye==0?220:342);i++)
    if(IsRuby(pixels[j*440+i])){count++;x+=i;y+=j;}
   if(count<4)throw new Exception("missing pupil "+eye+" / "+dx+" / "+dy);
   result[eye]=new Point(x/count,y/count);
  }
  return result;
 }
 static void Test(){
  var center=Centers(0,0);
  foreach(int dx in new[]{-10,0,10})foreach(int dy in new[]{-7,0,7}){
   var look=Centers(dx,dy);
   Console.WriteLine("Gaze {0},{1}: ({2:F0},{3:F0}) ({4:F0},{5:F0})",dx,dy,look[0].X,look[0].Y,look[1].X,look[1].Y);
   for(int k=0;k<2;k++){
    Vector v=look[k]-center[k];
    if(dx!=0&&v.X*Math.Sign(dx)<12||dy!=0&&v.Y*Math.Sign(dy)<(dx==0?4:1.8))throw new Exception("gaze direction");
   }
   if(Math.Abs((look[1]-look[0]).Length-(center[1]-center[0]).Length)>8)throw new Exception("convergence");
  }
 }
 [STAThread] public static void Main(string[] args){
  try{Icon();
  var match=new DrawingVisual();
  using(var dc=match.RenderOpen()){
    dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(23,23,23)),null,new Rect(0,0,233,236));
    dc.PushTransform(new TranslateTransform(-18,-8));
    dc.PushTransform(new ScaleTransform(.57,.57));
    var bust=new Art{outfit=1};
    bust.Draw(dc,"idle",0,0,false,0,0,false,0);
    dc.Pop();dc.Pop();
  }
  var thumb=new RenderTargetBitmap(233,236,96,96,PixelFormats.Pbgra32);thumb.Render(match);File.WriteAllBytes("face.png",Png(thumb));
  var visual=new DrawingVisual();RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
  using(var dc=visual.RenderOpen()){
   for(int i=0;i<3;i++){
    a.outfit=i;dc.PushTransform(new TranslateTransform(i*440,0));
    a.Draw(dc,"idle",0,0,false,0,0,false,0);dc.Pop();
   }
  }
  var proof=new RenderTargetBitmap(1320,432,96,96,PixelFormats.Pbgra32);proof.Render(visual);File.WriteAllBytes("Ashley.png",Png(proof));
  for(int i=0;i<3;i++){a.outfit=i;Test();}
  // Test consecutive poses, rapid retargets and all available animation modes.
  string[] samples="idle wave listen giggle pat sleep tear bloom ember serve eat bell flower help type hold pop dizzy rest land".Split(' ');
  var sheet=new DrawingVisual();
  using(var dc=sheet.RenderOpen()){
   int j=0;foreach(string mode in samples){
    a=new Art();a.outfit=j==6?0:j==7?1:j==8?2:j%3;
    for(int q=0;q<32;q++)a.motion.Advance(mode,q*.04,q/64.0,false,0,0,false,0,0,0,null);
    var pic=Frame(mode,1.28,.5,0,0,228,false);
    dc.DrawImage(pic,new Rect(j%5*228,j/5*228,228,228));j++;
   }
  }
  var verify=new RenderTargetBitmap(1140,912,96,96,PixelFormats.Pbgra32);verify.Render(sheet);File.WriteAllBytes("poses.png",Png(verify));
  var rig=new Motion();rig.Advance("idle",0,0,false,0,0,false,0,0,0,null);
  rig.Advance("idle",.06,0,false,8,0,false,0,0,0,null);
  if(rig.eyesX.x<rig.neckX.x+2)throw new Exception("Gaze lead");
  double now=.06,maxStep=0,maxTilt=0;
  foreach(string mode in samples){
    for(int n=0;n<30;n++){
      double x=rig.right.x.x,y=rig.right.y.x,tilt=rig.tilt.x;
      now+=.016;
      rig.Advance(mode,now,n/45.0,false,8,-4,n==22,.8,0,0,null);
      maxStep=Math.Max(maxStep,Math.Sqrt(Math.Pow(rig.right.x.x-x,2)+Math.Pow(rig.right.y.x-y,2)));
      maxTilt=Math.Max(maxTilt,Math.Abs(rig.tilt.x-tilt));
    }
  }
  Console.WriteLine("Interrupted actions: max right hand step {0:F2}, head angle step {1:F2}",maxStep,maxTilt);
  if(maxStep>16||maxTilt>4||double.IsNaN(maxStep))throw new Exception("joint discontinuity");
  for(int j=0;j<90;j++)rig.Advance("idle",now+=.016,0,false,0,0,false,0,0,0,null);
  if(Math.Abs(rig.right.x.x-170)>2||Math.Abs(rig.tilt.x)>.1)throw new Exception("settle");

  var expression=new Motion();
  for(int q=0;q<250;q++){
   string em=q<60?"idle":q<160?"tear":"idle";
   expression.Advance(em,q*.03,(q-60)*.01,false,0,0,false,0,0,0,null);
   if((q<60||q>188)&&expression.worry.x>.001||q==90&&expression.worry.x<.95)throw new Exception("brow recovery");
  }
  Console.WriteLine("Brow recovery passed.");

  foreach(string mode in samples){
    Motion check=new Motion();
    for(int i=0;i<120;i++){
     bool idle=i<10||i>=70;
     check.Advance(idle?"idle":mode,i*.025,idle?0:(i-10)/60.0,false,0,0,false,0,0,0,null);
     if((i==0||i==119)&&(check.left.lift.x>.055||check.right.lift.x>.055))throw new Exception("Idle sleeves "+mode);
     if(i==40&&mode=="wave"&&(check.left.lift.x>.055||check.right.lift.x<.5))throw new Exception("Wave sleeves");
     if(i==40&&mode=="pat"&&(check.left.lift.x<.5||check.right.lift.x<.5))throw new Exception("Pat sleeves");
    }
  }
  Console.WriteLine("Arm visibility passed");
  var angles=new DrawingVisual();
  using(var context=angles.RenderOpen()){
    for(int j=0;j<8;j++){
      string mode=new[]{"idle","idle","idle","idle","pat","sleep","listen","tear"}[j];
      a=new Art{outfit=new[]{0,1,2,1,1,0,1,0}[j]};
      double dx=j==0?-10:j==1?10:0,dy=j==0?-7:j==1?7:0;
      for(int q=0;q<30;q++)a.motion.Advance(mode,q*.04,.45,false,dx,dy,false,0,0,0,null);
      if(j==2||j==3)a.motion.lid.x=j==2?.45:.8;
      context.PushTransform(new TranslateTransform(j%4*440,j/4*440));
      var pose=Frame(mode,1.16,.45,dx,dy,440,false);
      context.DrawImage(pose,new Rect(0,0,440,440));context.Pop();
    }
  }
  var bitmap2=new RenderTargetBitmap(1760,880,96,96,PixelFormats.Pbgra32);bitmap2.Render(angles);File.WriteAllBytes("detail.png",Png(bitmap2));

  var manual=new DrawingVisual();
  using(var dc=manual.RenderOpen()){
    for(int j=0;j<6;j++){
      var paws=new Paws();a=new Art{outfit=j%3};
      for(int q=0;q<=45;q++){
        if(q==42&&j>=3)paws.Click(1.68);
        if(q==44&&j<3)paws.Key(1.76);
        if(q%8==0&&q<=24)paws.Key(q*.04);
        paws.Step(.04*q);
        a.motion.Advance("type",.04*q,.5,false,2,-1,false,0,0,0,paws);
      }
      if(j>=3&&(paws.clicks!=1||paws.reach<.99))throw new Exception("Mouse contact");
      dc.DrawImage(Paint("type",1.8,.5,false,400,true,paws),new Rect(j%3*400,j/3*400,400,400));
    }
  }
  var work=new RenderTargetBitmap(1200,800,96,96,PixelFormats.Pbgra32);work.Render(manual);File.WriteAllBytes("desk.png",Png(work));
  // Inspect both keyboard strikes, the approach, contact and retraction, at desktop scale.
  var strip=new DrawingVisual();
  using(var dc=strip.RenderOpen()){
   for(int j=0;j<12;j++){
    a=new Art{outfit=1};
    var hands=new Paws();
    hands.left=j==0?1:0; hands.right=j==2?1:0;
    hands.reach=j<3?0:j<=7?(j-3)*.25:(11-j)*.25;hands.click=j==7?1:0;
    var shot=Paint("type",j==0?1.15:1.3,.5,false,792,true,hands);
    var crop=new CroppedBitmap(shot,new Int32Rect(210,495,414,235));
    dc.DrawImage(crop,new Rect((j%3)*414,(j/3)*235,414,235));
   }
  }
  var detail=new RenderTargetBitmap(1242,940,96,96,PixelFormats.Pbgra32);detail.Render(strip);
  File.WriteAllBytes("wrists.png",Png(detail));
  if(args.Length==0)return;
  var frames=new GifBitmapEncoder();a=new Art();a.outfit=1;
  var events=new Paws();int keys=0,clicks=0;
  for(int i=0;i<225;i++){
   double t=i*.04;
   if((i>=16&&i<74&&i%5==1)||(i>=119&&i<163&&i%3==2)||(i>=165&&i<=181&&i%6==1)){events.Key(t);keys++;}
   if(i==79||i==86||i==95||i==96||i==165||i==174||i==179){events.Click(t);clicks++;}
   bool writing=events.Live(t);
   if(writing)events.Step(t);
   if(events.click>.05&&events.reach<.99)throw new Exception("Early mouse press");
   if(events.right>.05&&events.reach>.01)throw new Exception("Return to keys");
   var b=Paint(writing?"type":"idle",t,.5,false,312,true,writing?events:null);
   if(i==0)Quant(new CroppedBitmap(work,new Int32Rect(0,0,800,800)),800);
   var preview=Quant(b,312);
   if(i==37||i==82||i==95||i==98||i==177)File.WriteAllBytes("check"+i+".png",Png(preview));
   frames.Frames.Add(BitmapFrame.Create(preview));
  }
  Console.WriteLine("Live input test: {0} keys, {1} clicks.",events.keyHits,events.clicks);
  if(keys!=events.keyHits||clicks!=events.clicks)throw new Exception("Lost input");
  SaveLoop(frames,"Ashley-v1.2.3.gif");}catch(Exception ex){Console.Error.WriteLine(ex.Message);Environment.ExitCode=1;}
 }

 static void SaveLoop(GifBitmapEncoder gif,string path){
  using(var ms=new MemoryStream()){
   gif.Save(ms);byte[] data=ms.ToArray();int h=13+((data[10]&128)==0?0:3*(2<<(data[10]&7)));
   using(var w=new BinaryWriter(File.Create(path))){
    data[4]=57;w.Write(data,0,h);w.Write(new byte[]{33,255,11,78,69,84,83,67,65,80,69,50,46,48,3,1,0,0,0});
    while(h<data.Length){
     int st=h;byte k=data[h++];
     if(k==59){w.Write(k);break;}
     if(k==44){
      w.Write(new byte[]{33,249,4,4,4,0,0,0});h+=9;if((data[h-1]&128)>0)h+=3*(2<<(data[h-1]&7));h++;
     }else if(k==33)h++;else throw new Exception("GIF");
     while(data[h]>0)h+=1+data[h];h++;
     if(k!=33||data[st+1]!=249)w.Write(data,st,h-st);
    }
   }
  }
 }
}
}
