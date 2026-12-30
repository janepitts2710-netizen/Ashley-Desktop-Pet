using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Ashley {
public partial class Art {
    // Pixel coordinates relative to each portrait's facial midline, at source resolution.
    sealed class Plate {
        public BitmapSource head,coat;
        public readonly BitmapSource[] temple=new BitmapSource[2];
        public readonly BitmapSource[] iris=new BitmapSource[2];
        public readonly int[] eyes;
        const int W=660,H=724,C=W/2;
        static BitmapSource Pixels(int[] p,int w,int h){
            var b=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,p,4*w);b.Freeze();return b;
        }
        public static Plate[] Load(){
            using(var stream=typeof(Art).Assembly.GetManifestResourceStream("Ashley.Original.png")){
                var frame=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                if(frame.PixelWidth!=2172||frame.PixelHeight!=724)throw new Exception("Original.png size");
                var bitmap=new FormatConvertedBitmap(frame,PixelFormats.Pbgra32,null,0);
                return new[]{new Plate(bitmap,384,315,451,0),new Plate(bitmap,1064,996,1130,1),new Plate(bitmap,1790,1722,1858,2)};
            }
        }
        // Discard disconnected alpha specks in the transparent gutters and keep the soft rim.
        static void Isolate(int[] pixels){
            int[] queue=new int[pixels.Length];bool[] keep=new bool[pixels.Length];
            int tail=0;
            queue[tail++]=W*365+C;keep[queue[0]]=true;
            for(int i=0;i<tail;i++){
                int n=queue[i];int x=n%W;
                if(((uint)pixels[n]>>24)<105)continue;
                for(int k=0;k<4;k++){
                    if(k==0&&x==0||k==1&&x==W-1)continue;
                    int j=n+(k==0?-1:k==1?1:k==2?-W:W);
                    if(j>=0&&j<pixels.Length&&!keep[j]){keep[j]=true;queue[tail++]=j;}
                }
            }
            for(int i=0;i<pixels.Length;i++)if(!keep[i])pixels[i]=0;
        }
        // Only pixels reachable from outside the ink outline can be cut away.
        // This protects the silver hair, eye whites, cuffs and collar.
        static void StripRim(int[] p){
            var seen=new bool[p.Length];var q=new int[p.Length];
            int tail=0;
            for(int i=0;i<p.Length;i++){
                if(i%W==0 || i%W==W-1 || i<W || i>=p.Length-W){q[tail++]=i;seen[i]=true;}
            }
            // The source has an extra white plinth enclosed by a second dark contour.
            // Open that contour from below, stopping at the first hem above the plinth.
            for(int x=-190;x<=190;x++){
                int ix=C+x;
                int y=H-1;
                Func<int,int> green=yy=>p[yy*W+ix]>>8&255;
                Func<int,bool> dark=yy=>((uint)p[yy*W+ix]>>24)>180&&green(yy)<100;
                while(y>620&&!dark(y))y--;
                while(y>620&&dark(y))y--;
                if(y<=620)continue;
                int end=y;while(y>610&&!dark(y))y--;
                if(y<=610||end-y<3||end-y>41||y<679-0.0016*x*x)continue;
                for(int j=y+2;j<H;j++)p[j*W+ix]=0;
            }
            for(int x=-214;x<=214;x++){
                int y0=(int)(695-.00133*x*x);
                for(int y=y0;y<H;y++)p[y*W+C+x]=0;
            }
            for(int i=0;i<tail;i++){
                int n=q[i], x=n%W;
                int a=(int)((uint)p[n]>>24), g=(p[n]>>8)&255;
                if(a<232){a=0;g=0;}
                if(a>145&&g<60)continue;
                if(a>145&&g<228){
                    int alpha=(228-g)*255/168;
                    p[n]=(alpha<<24)|((43*alpha/255)<<16)|((24*alpha/255)<<8)|(45*alpha/255);
                    if(g<185)continue;
                }else p[n]=0;
                for(int k=0;k<4;k++){
                    if(k==0&&x==0||k==1&&x==W-1)continue;
                    int j=n+(k==0?-1:k==1?1:k==2?-W:W);
                    if(j>=0&&j<p.Length&&!seen[j]){seen[j]=true;q[tail++]=j;}
                }
            }
        }
        Plate(BitmapSource src,int cx,int l,int r,int costume){
            eyes=new[]{l-cx,r-cx};
            var face=new int[W*H];src.CopyPixels(new Int32Rect(cx-C,0,W,H),face,W*4,0);
            Isolate(face);StripRim(face);Isolate(face);
            // The beret touches the curl, enclosing a tiny patch of the sticker.
            if(costume==1)for(int y=40;y<=67;y++)for(int x=C-30;x<C+51;x++){
                int n=y*W+x;if(((face[n]>>8)&255)>185&&y>=47)face[n]=0;
            }
            for(int i=0;i<2;i++){
                // Keep both highlights, the coloured iris and the original lower arc.
                int[] pixels=new int[64*62];
                for(int y=0;y<62;y++)for(int x=0;x<64;x++){
                    int sy=y+370, sx=x-32;
                    double width=29.6*Math.Sqrt(Math.Max(0,1-Math.Pow((sy-396)/34.0,2)));
                    if(Math.Abs(sx)>width+1.7)continue;
                    int color=face[Math.Max(389,sy)*W+C+eyes[i]+sx];
                    if(sy<389 && Math.Abs(sx)<21)color=face[392*W+C+eyes[i]+14];
                    if(sy<389 && Math.Abs(sx)>width-2.5)color=unchecked((int)0xFF29152B);
                    pixels[y*64+x]=color;
                }
                iris[i]=Pixels(pixels,64,62);
                int[] patch=new int[41*33];
                for(int y=0;y<33;y++)for(int x=0;x<41;x++){
                    int sx=C+eyes[i]+(i*2-1)*(x+35);
                    if(y>32-(x-17)*.62&&x>17)continue;
                    if(y<3)continue;
                    patch[41*y+x]=face[(360+y/8)*W+sx];
                }
                temple[i]=Pixels(patch,41,33);
            }
            // Trace the chin, neck, locks and coat separately. The collar is extended
            // under the hair to accommodate a change of head angle.
            var mask=new DrawingVisual();
            using(var d=mask.RenderOpen()){
                d.PushTransform(new TranslateTransform(C,0));
                string collar=costume==0?
                    "L-52 532 Q-39 526 -32 503 Q0 508 35 502 Q41 526 55 532":
                    "L-50 534 L-40 529 L-56 505 L-45 500 Q0 508 46 500 L58 505 L45 530 L55 534";
                var outline=Geometry.Parse("M-204 739 L-204 673 L-184 660 Q-178 643 -158 621 L-148 618 C-119 630 -92 617 -85 595 Q-115 611 -117 590 Q-80 567 -76 543 "+collar+" L78 544 Q85 568 121 591 Q116 606 90 595 Q108 628 148 619 L159 621 Q180 641 188 656 L212 673 L212 739 Z");
                d.DrawGeometry(Brushes.White,null,outline);d.Pop();
            }
            var map=new RenderTargetBitmap(W,H,96,96,PixelFormats.Pbgra32);map.Render(mask);
            int[] m=new int[face.Length],body=new int[W*(H-430)];map.CopyPixels(m,W*4,0);
            // The base spans the entire bottom of the sticker, after removing the plinth.
            for(int y=661;y<H;y++)for(int x=0;x<W;x++){
                if(y>=676||Math.Abs(x-C)<181+(y-661)*1.4)m[y*W+x]=-1;
            }
            for(int y=430;y<H;y++)for(int x=0;x<W;x++){
                int n=y*W+x,b=n-430*W;
                if(m[n]!=0)body[b]=face[n];
                if(m[n]==-1)face[n]=0;
                else if(m[n]==0&&Math.Abs(x-C)<199&&y>=467){
                    int k=y;
                    while(k<Math.Min(y+47,H)&&m[k*W+x]==0)k++;
                    if(k>=Math.Min(y+47,H))continue;
                    int a=Math.Abs(x-C);
                    if(a<35)body[b]=unchecked((int)0xffefc5bf);
                    else if(a<158)body[b]=costume==2?unchecked((int)0xffe7dce5):unchecked((int)0xff433848);
                    else if(a<=184)body[b]=unchecked((int)0xff291829);
                }
            }
            head=Pixels(face,W,H);coat=Pixels(body,W,H-430);
        }
    }
    static readonly Lazy<Plate[]> artSheets=new Lazy<Plate[]>(Plate.Load);
    const double unit=.272,top=4.65;
    void Portrait(Motion h,double t,double tap,double wig,string mode,double phase){
        Plate pl=artSheets.Value[outfit];
        double x=h.neckX.x*.45+h.sway-.95*h.attention.x;
        double y=h.down.x+.74*h.breath+h.neckY.x*.43+tap;
        double tilt=h.tilt.x+.48*sin(t*1.51+.7);
        double lag=Math.Tanh((h.hair.x+.55*wig)*.08);
        // Torso follows through the neck. Residual angular inertia is applied to the hair.
        T(.76*x,.54*y);A(.76*tilt,112,141);
        T(112,top);S(unit,unit);
        const string join="M-197 606 Q-207 639 -182 657 L-155 649 L149 649 L183 655 Q206 635 197 608 L113 550 L-110 550 Z";
        Path(join,ink,6);
        End(2);
        S(1+.002*h.breath,1-.009*h.breath,112,193);
        g.DrawImage(pl.coat,new Rect(112-330*unit,top+430*unit,660*unit,294*unit));End(3);
        T(x,y);A(tilt+lag*1.05,112,141);
        T(112,top);S(unit,unit);
        g.DrawImage(pl.head,new Rect(-330,0,660,724));
        for(int i=0;i<2;i++)AnimateEye(pl,i,h);
        double expression=Math.Max(Math.Max(h.round.x,h.smile.x),h.worry.x);
        if(expression>.001){
            g.PushOpacity(ease(expression/.28));
            E(0,463,24,9.5,"#FFEDE6");End();
        }
        End(2);
        if(expression>.001){g.PushOpacity(ease(expression/.28));Mouth();End();}
        if(mode=="tear"&&h.weight>.01){
            g.PushOpacity(Window(phase,.16,.26,.41,.53));
            E(88,117+Math.Min(7,phase*22),2.12,3.54,"#A9DEFF",.58);End();
        }
        End(2);
    }
    static readonly Geometry socket=Geometry.Parse("M-33 387 L43 387 Q43 418 20 428 Q0 433 -17 428 Q-31 420 -33 404Z");
    void AnimateEye(Plate pl,int i,Motion h){
        int side=i==0?-1:1;
        double shut=Math.Max(h.blink,h.lid.x),joy=h.smile.x;
        double dx=h.eyesX.x*.94,dy=h.eyesY.x*.79;
        double glance=ease((Math.Abs(dx)+Math.Abs(dy))/.85);
        bool dizzy=h.spin.x>.58;
        T(pl.eyes[i],0);S(side,1);
        if(glance>.001&&shut<.94&&!dizzy){
            g.PushOpacity(glance);
            g.PushClip(socket);
            R(-34,386,84,48,1,"#FFF9F9",0);
            S(side,1);
            g.DrawImage(pl.iris[i],new Rect(dx-32,dy+370,64,62));
            End(3);
        }
        if(shut>.001||dizzy){
            double closed=dizzy?1:ease((shut-.62)/.22);
            // Mask the eye only inside its original fringe and cheek contours.
            g.PushOpacity(dizzy?1:ease(shut/.15));
            g.DrawImage(pl.temple[i],new Rect(35,361,41,33));
            Path("M-38 374 L-29 369 L35 365 L42 382 Q48 416 32 428 Q20 434 -11 432 Q-36 432 -37 400 Z","#FFEFE9",0);
            End();
            if(!dizzy&&closed<.999){
                double aperture=1-shut;
                g.PushOpacity(1-closed);
                T(0,407-407*aperture);S(1,aperture);
                g.PushClip(socket);
                R(-34,386,84,48,1,"#FFF9F9",0);
                S(side,1);g.DrawImage(pl.iris[i],new Rect(dx-32,dy+370,64,62));End(4);
                T(0,380+shut*26);
                Path("M-34 4 L-30 -4 Q26 -3 55 -8 Q54 -3 43 4Z",ink,1.6);End(2);
            }
            if(dizzy){
                T(0,402);S(2.45,2.45);
                Path("M0 0 C6 -6 10 7 1 7 C-10 7 -11 -9 2 -9 C16 -9 15 13 0 13",null,2.6);End(2);
            }else if(closed>.001){
                g.PushOpacity(closed);
                Path(joy>.45?"M-29 408 Q0 383 33 405 L41 402":"M-29 402 Q0 419 34 402 L41 398",null,8.0);End();
            }
        }
        if(h.worry.x>.001&&outfit!=0){
            g.PushOpacity(h.worry.x);
            Path(outfit==1?"M-32 330 Q-8 321 29 332 L26 320 L-24 317Z":"M-36 357 L22 333 L20 322 L-33 344Z","#FFEDE7",0);
            Path("M-29 320 Q-10 334 26 336",null,4.7);End();
        }
        End(2);
    }
}
}


