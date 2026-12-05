namespace Sexy;

public sealed partial class BlitzLightningStormState
{
    // Native0x9b5c initializes this palette at0x33d418. Color -1 reads the
    // preceding green record0x33d408; retain that target behavior.
    private static readonly NativeColor[] DrawingColors=[new(0,255,0),new(255,255,0),new(255,255,255),
        new(0,128,255),new(255,32,32),new(255,0,255),new(255,128,0),new(0,255,0),new(0,0,0)];

    // Complete storm Draw0xaf36c and its thunk0xaf6f8. Each paired strip has
    // seven quads, each drawn as two colored and two white-core triangles.
    // It does not call the zap renderer or alter the caller's blend mode.
    public void DrawNative(Action<NativeColor> color,Action<NativePoint,NativePoint,NativePoint> triangle)
    {
        for(int index=0;index<Lightning.Count;index++)
        {
            var line=Lightning[index];float gain=(1f-line.Float(0x80))*8f;if(gain>1f)gain=1f;
            int gray=DrawWord((double)gain*255d);var source=DrawingColors[unchecked(Storage.Int(0x18)+1)];
            var outer=new NativeColor(Word((float)source.R*gain),Word((float)source.G*gain),Word((float)source.B*gain));
            for(int segment=0;segment<7;segment++)
            {
                int p=segment*16;float ax=line.Float(p),ay=line.Float(p+4),bx=line.Float(p+8),by=line.Float(p+12),
                    cx=line.Float(p+16),cy=line.Float(p+20),dx=line.Float(p+24),dy=line.Float(p+28);
                color(outer);triangle(Point(ax,ay),Point(dx,dy),Point(cx,cy));triangle(Point(ax,ay),Point(bx,by),Point(dx,dy));
                color(new(gray,gray,gray));
                NativePoint left=Point(ax*.3f+bx*.7f,ay*.3f+by*.7f),right=Point(dx*.3f+cx*.7f,dy*.3f+cy*.7f),
                    center=Point(cx*.3f+dx*.7f,cy*.3f+dy*.7f),left2=Point(bx*.3f+ax*.7f,by*.3f+ay*.7f);
                triangle(left,right,center);triangle(left,left2,right);
            }
        }
        static NativePoint Point(float x,float y)=>new(Word(x),Word(y));
    }
    public static byte[] CopyDrawingPalette()
    {
        var raw=new CEffectState(DrawingColors.Length*16);
        for(int i=0;i<DrawingColors.Length;i++){var c=DrawingColors[i];raw.Int(i*16,c.R);raw.Int(i*16+4,c.G);raw.Int(i*16+8,c.B);raw.Int(i*16+12,c.A);}
        return raw.CopyNativeState();
    }
    private static int DrawWord(double value)
    {if(double.IsNaN(value))return 0;if(value>=2147483648d)return int.MaxValue;if(value<=-2147483648d)return int.MinValue;return unchecked((int)value);}
}

public sealed partial class CBoardBej3State
{
    // Complete shared progress drawing0x103cc, using the original board's
    // progress rectangle fields and resource dimensions in both orientations.
    public void DrawProgressNative(float progress,byte warning,BlitzBoardDrawCalls c,Action<bool> fastStretch)
    {
        fastStretch(true);if(warning!=0){c.Colorize(true);c.Color(new(255,128,128));c.DrawMode(1);}
        int x=Int(0x110),y=Int(0x114),width=Int(0x118),height=Int(0x11c);
        if(height<width)
        {
            NativePoint fill=c.ImageSize(0x2f6298),top=c.ImageSize(0x2f6290),shadow=c.ImageSize(0x2f62a0);
            int pixels=SignedFloatWord((float)unchecked(width-top.X)*progress);
            c.Stretch(0x2f62a0,unchecked(pixels+x),y,unchecked(width-pixels),shadow.Y);
            c.Stretch(0x2f6298,x,y,pixels,fill.Y);c.Image(0x2f6290,unchecked(pixels+x),y);
        }
        else
        {
            NativePoint fill=c.ImageSize(0x2f629c),top=c.ImageSize(0x2f6294);
            int pixels=SignedFloatWord((float)unchecked(height-top.Y)*progress),py=unchecked(height+y-pixels);
            c.Color(new(0,0,0,127));c.Fill(new(x,y,fill.X,unchecked(height-pixels)));c.Color(c.White);
            c.Stretch(0x2f629c,x,py,fill.X,pixels);c.Image(0x2f6294,x,unchecked(py-top.Y));
        }
        c.DrawMode(0);c.Colorize(false);
    }
}
