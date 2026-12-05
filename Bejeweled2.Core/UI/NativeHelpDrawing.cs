namespace Sexy;

public sealed record NativeHelpDrawCalls(Action<NativeGemDraw> Image,Action<NativeSourceRect,NativeColor> Fill,
    Action Title,Action<NativeSourceRect,string,int,int,NativeColor> Text,
    Func<uint,int,NativeSourceRect>? ImageCel=null,Func<uint,int>? FrameCount=null);

public static partial class NativeHelpDrawing
{
    private static readonly uint[] Gems=[0x2f61b8,0x2f6190,0x2f61bc,0x2f61c0,0x2f61c4,0x2f61c8,0x2f61cc];
    private static readonly uint[] Shrink=[0x2f61d4,0x2f61d8,0x2f61dc,0x2f61e0,0x2f61e4,0x2f61e8,0x2f61ec];
    // Original UTF-32 literals0x259d58/0x259df0/0x259e88/0x259f08.
    private static readonly string[] Messages=["SWAP ADJACENT GEMS\nTO MAKE SETS OF 3.","CLEAR MULTIPLE SETS FOR EXTRA POINTS.","4 GEMS WILL CREATE A POWER GEM.","5 GEMS WILL CREATE A HYPERCUBE."];

    // Complete ordinary branches of Help Draw0x270dc, with full helper logic
    // Gem0x262fc, Swap0x26428 and Arrow0x26130. Graphics/string ownership adapts
    // to ordered requests. Blitz panels are in NativeHelpBlitzDrawing.cs.
    public static void DrawOrdinary(int panel,int width,int height,int tick,float alpha,NativeHelpGrid grid,
        NativeHelpAnimation animation,double starFade,double starRotation,double starRotation2,NativeHelpDrawCalls c)
    {
        if(unchecked((uint)panel)>3)throw new ArgumentOutOfRangeException(nameof(panel));
        float[] v=animation.Values;float panelAlpha=v[0],scale=v[5],special=v[6];int[] x=grid.Columns,y=grid.Rows;
        c.Fill(new(0,0,width,height),new(0,0,0,unchecked((int)(alpha*200f))));c.Title();
        if(panel is 0 or 1)
        {
            Gem(x[0],y[0],2,scale);Swap(x[1],y[0],0,40,3,panel==0?1:scale,v[3]);Gem(x[2],y[0],2,scale);
            Gem(x[0],y[1],panel==0?0:3,panel==0?1:scale);Swap(x[1],y[1],0,-40,2,scale,v[2]);Gem(x[2],y[1],panel==0?4:3,panel==0?1:scale);
            Arrow(unchecked(x[1]+20),y[1]);
        }
        else if(panel==2)
        {
            int gemX=x[1],gemY=unchecked(y[1]-(int)(Math.Sin((double)v[4])*40.0));
            Gem(x[0],y[0],2,scale);Swap(x[1],y[0],0,40,3,1,v[3]);Gem(x[2],y[0],2,scale);Gem(x[3],y[0],2,scale);
            Gem(x[0],y[1],0,1);Swap(gemX,gemY,0,0,2,1,v[2]);Gem(x[2],y[1],4,1);Gem(x[3],y[1],0,1);
            float brightness=((panelAlpha*255f)*alpha)*special;double pulse=Math.Abs((starFade+starFade)-1.0);
            c.Image(new(0x2f62d4,unchecked(gemX-9),unchecked(gemY-9),default,White(unchecked((int)((double)brightness*pulse))),true,true,starRotation));
            c.Image(new(0x2f62d4,unchecked(gemX-9),unchecked(gemY-9),default,White(unchecked((int)((double)brightness*(1.0-pulse)))),true,true,starRotation2));
            Arrow(unchecked(x[1]+20),y[1]);
        }
        else
        {
            int gemX=x[2],gemY=unchecked(y[1]-(int)(Math.Sin((double)v[4])*40.0));
            Gem(x[0],y[0],2,scale);Gem(x[1],y[0],2,scale);Swap(x[2],y[0],0,40,3,1,v[3]);Gem(x[3],y[0],2,scale);Gem(x[4],y[0],2,scale);
            Gem(x[0],y[1],4,1);Gem(x[1],y[1],0,1);Swap(gemX,gemY,0,0,2,1f-special,v[2]);Gem(x[3],y[1],4,1);Gem(x[4],y[1],0,1);
            int frame=(tick/6)%20;if(frame>=0)c.Image(new(0x2f6194,gemX,gemY,new(frame*40,0,40,40),White(unchecked((int)(((special*255f)*panelAlpha)*alpha))),false));
            Arrow(unchecked(x[2]+20),y[1]);
        }
        c.Text(grid.TextFrame,Messages[panel],-1,0,White(unchecked((int)((panelAlpha*255f)*alpha))));

        void Gem(int gx,int gy,int color,float size)
        {
            NativeColor tint=White(unchecked((int)((panelAlpha*255f)*alpha)));
            int shrink=unchecked((int)((1.0-(double)size)*7.0)),frame=unchecked(shrink-1);
            if(shrink==0)c.Image(new(Gems[color],gx,gy,new(0,0,40,40),tint,false));
            else if(frame>=0 && frame<6)c.Image(new(Shrink[color],gx,gy,new(frame*40,0,40,40),tint,false)); // Native DrawImageCel also rejects negative indices.
        }
        void Swap(int gx,int gy,int dx,int dy,int color,float size,float selector)
        {
            double sine=Math.Sin((double)v[4]);gx=unchecked(gx+(int)((double)dx*sine));gy=unchecked(gy+(int)(sine*(double)dy));
            Gem(gx,gy,color,size);c.Image(new(0x2f623c,gx,gy,new(0,0,39,39),White(unchecked((int)(((panelAlpha*255f)*alpha)*selector))),false));
        }
        void Arrow(int ax,int ay)=>c.Image(new(0x2f5ff8,unchecked(ax-17/2),unchecked(ay-34/2),new(0,0,17,34),White(unchecked((int)(((panelAlpha*255f)*alpha)*v[1]))),false));
        static NativeColor White(int a)=>new(255,255,255,a);
    }
}
