namespace Sexy;

public readonly record struct NativeSourceRect(int X,int Y,int Width,int Height);
// ImageGlobal zero denotes GameApp's generated power-gem cache (+0x348).
// ImageGlobal uint.MaxValue is a filled rectangle; Source supplies its size.
// All other values identify original image globals, not guessed resource IDs.
public readonly record struct NativeGemDraw(uint ImageGlobal,int X,int Y,NativeSourceRect Source,
    NativeColor Color,bool Additive,bool Rotated=false,double Angle=0);

public sealed partial class CBoardBej2State
{
    private static readonly uint[] GemImages=[0x2f61b8,0x2f6190,0x2f61bc,0x2f61c0,0x2f61c4,0x2f61c8,0x2f61cc];
    private static readonly uint[] ShrinkImages=[0x2f61d4,0x2f61d8,0x2f61dc,0x2f61e0,0x2f61e4,0x2f61e8,0x2f61ec];

    // Native qsort comparator 0x00061334, including unordered float equality.
    // CLR sorting supplies temporary vector ownership; native libc tie ordering
    // is not established by the current instruction captures.
    public static int ComparePieceDrawDepth(CPieceBej2 first,CPieceBej2 second)
    {
        float a=first.Float(0xc),b=second.Float(0xc);
        return a<b?-1:a>b?1:0;
    }
    public CPieceBej2[] GetPieceDrawOrder()
    {
        CPieceBej2[] result=Grid.Where(piece=>piece is not null).Select(piece=>piece!).ToArray();
        Array.Sort(result,ComparePieceDrawDepth);return result;
    }

    // Base gem/power glow/hypercube passes of 0x00074808, regions beginning
    // 0x0007585c, 0x00075f00, 0x00076168, 0x0007620c, 0x00075fb8 and
    // 0x00075c8c. Neighbor overlays, sparkles and selection follow separately.
    // The native global gate at 0x002e5594 is a double initialized to 1.
    public IReadOnlyList<NativeGemDraw> BuildBaseGemDraws(CPieceBej2 piece,bool ordinaryGemsEnabled=true)
    {
        var result=new List<NativeGemDraw>(4);
        float opacity=GemShowPercent*PauseFade,alpha=opacity*255f;
        int x=(int)piece.X,y=(int)piece.Y;
        if(piece.Color<7 && ordinaryGemsEnabled)
        {
            int color=piece.Color,frameX=unchecked(piece.SpinFrame*40);
            if(piece.Shrinking)
            {
                if(piece.ShrinkSize>=0 && piece.ShrinkSize<6)Sprite(ShrinkImages[color],new(unchecked(piece.ShrinkSize*40),0,40,40),new(255,255,255,(int)alpha));
            }
            else if(!piece.Bombified || piece.Float(0xc)!=0f)
                Sprite(GemImages[color],new(frameX,0,40,40),new(255,255,255,(int)alpha));
            else
            {
                float pulse=Math.Abs((float)((PowerGemPhase+PowerGemPhase)-1.0));
                if(frameX!=0)
                {
                    Sprite(GemImages[color],new(frameX,0,40,40),new(255,255,255,(int)alpha));
                    int shade=(int)((pulse*255f)*opacity);
                    Sprite(piece.SpinFrame<10?0x2f62bcu:0x2f62ccu,
                        new(piece.SpinFrame<10?frameX:unchecked(frameX-400),piece.SpinFrame<10?unchecked(color*40):0,40,40),
                        new(shade,shade,shade),true);
                }
                else
                {
                    int intensity=(int)((double)(pulse*10f)-.5);
                    Sprite(intensity==-1?GemImages[color]:0,
                        intensity==-1?new(frameX,frameX,40,40):new(unchecked(intensity*40),unchecked(color*40),40,40),
                        new(255,255,255,(int)alpha));
                }
            }
            result.AddRange(BuildPowerGemEffectDraws(piece));
        }
        else if(piece.Color==10)
        {
            float fade=piece.EffectNum==1?1f-piece.EffectPercent:1f;
            int frame=(Tick/6)%20;
            // Native DrawImageCel rejects negative/out-of-range frame indices.
            if(frame>=0)Sprite(0x2f6194,new(frame*40,0,40,40),new(255,255,255,(int)((opacity*fade)*255f)));
        }
        return result;
        void Sprite(uint image,NativeSourceRect source,NativeColor color,bool additive=false)=>result.Add(new(image,x,y,source,color,additive));
    }
    // Shared by normal gems and the PC OLDSKOOL base sprite. Keep the
    // mobile rotating power effect independent of the base/shrink artwork.
    public IReadOnlyList<NativeGemDraw> BuildPowerGemEffectDraws(CPieceBej2 piece)
    {
        if(!piece.Bombified||piece.Color>=7)return Array.Empty<NativeGemDraw>();
        float alpha=GemShowPercent*PauseFade*255f,brightness=Field3494*alpha;
        double pulse=Math.Abs((PowerGemPhase+PowerGemPhase)-1.0);
        int x=(int)piece.X,y=(int)piece.Y;
        return new NativeGemDraw[]{
            new(0x2f62d4,unchecked(x-9),unchecked(y-9),default,new(255,255,255,(int)((double)brightness*pulse)),true,true,PowerGemRotation),
            new(0x2f62d4,unchecked(x-9),unchecked(y-9),default,new(255,255,255,(int)((double)brightness*(1.0-pulse))),true,true,PowerGemOffset)};
    }

    // 0x00075a74..0x00075c18. Highlights are drawn on the secondary additive
    // graphics context; only a settled, unselected/non-swap piece is eligible.
    public IReadOnlyList<NativeGemDraw> BuildPieceLightingDraws(CPieceBej2 piece)
    {
        var result=new List<NativeGemDraw>();
        if(Field3494<=0f || piece.Color>=10 || piece.Shrinking || piece.SpinFrame!=0 ||
            ReferenceEquals(piece,SwapPieceA) || ReferenceEquals(piece,SelectedPiece))return result;
        float opacity=GemShowPercent*PauseFade;
        for(int i=0;i<9;i++)
        {
            float light=piece.Float(0x34+i*4);if((double)light<=.01)continue;
            float intensity=((Field3494*opacity)*light)*255f;
            int shade=(int)Math.Min(255f,intensity);
            result.Add(new(0x2f62c4,unchecked((int)piece.X+piece.Int(0x68)),unchecked((int)piece.Y+piece.Int(0x6c)),
                new(i*40,unchecked(piece.Color*40),40,40),new(shade,shade,shade),true));
        }
        return result;
    }

    // 0x000753c0..0x00075670, after the sparkles. Swap outlines use the
    // original float SwapStep (+0xe94), not the tutorial selection fades.
    public IReadOnlyList<NativeGemDraw> BuildSelectionDraws()
    {
        var result=new List<NativeGemDraw>(3);
        if(PauseFade<1f && AppDialogCount==0 && FieldB8==1)return result;
        if(SelectedPiece is {} selected)Outline(selected,(int)(GemShowPercent*255f));
        float alpha=(GemShowPercent*255f)*SwapScale;
        if(SwapPieceA is {} first)Outline(first,(int)alpha);
        if(SwapPieceB is {} second)Outline(second,(int)alpha);
        return result;
        void Outline(CPieceBej2 piece,int alpha)=>result.Add(new(0x2f623c,(int)piece.X,(int)piece.Y,new(0,0,39,39),new(255,255,255,alpha),false));
    }

    // 0x00075670..0x00075680 via 0x00076410. Flash uses the ten-cell POWER_GLOW
    // sheet; its native cel dimensions are 102x107, centered on a 40px piece.
    public IReadOnlyList<NativeGemDraw> BuildHyperFlashDraws()
    {
        if(!HyperFlashActive)return Array.Empty<NativeGemDraw>();
        float phase=HyperFlashPercent;
        float alpha=Math.Min((1f-Math.Abs((phase+phase)-1f))*4f,1f);
        int frame=unchecked((int)(phase*30f)%10);
        if(frame<0)return Array.Empty<NativeGemDraw>();
        return new NativeGemDraw[]{new(0x2f62c0,unchecked(HyperFlashX-31),unchecked(HyperFlashY-33),
            new(frame*102,0,102,107),new(255,255,255,(int)(alpha*255f)),true)};
    }

    // 0x00074ec8..0x000753c0 and out-of-line sparkle branches. The paired
    // pass uses the original +0xb0/+0xb4 offsets to mark both ends of a hint.
    public IReadOnlyList<NativeGemDraw> BuildSparkleDraws(CPieceBej2 piece)
    {
        var result=new List<NativeGemDraw>();int life=piece.SparkleLife,frame=piece.SparkleFrame;
        if(life<=0)return result;
        float opacity=GemShowPercent*PauseFade;
        for(int pass=0;pass<2;pass++)
        {
            if(pass==1 && piece.Int(0xb0)==0 && piece.Int(0xb4)==0)break;
            int x=(int)(piece.X+(pass==0?0f:unchecked(piece.Int(0xb0)*40))),
                y=(int)(piece.Y+(pass==0?0f:unchecked(piece.Int(0xb4)*40)));
            if(pass==0)
            {
                int alpha=(int)((opacity*Math.Min(life*.1f,1f))*255f);
                if(life>=80)Sparkle(frame%14,(int)(x+6.09375),(int)(y-3.28125),alpha);
                if(frame>7 && life>39)Sparkle(unchecked(frame-8)%14,(int)(x-4.6875),(int)(y+1.40625),alpha);
                if(frame>15 && life>=0)Sparkle(unchecked(frame-16)%14,(int)(x+2.34375),(int)(y+8.90625),alpha);
            }
            if(life>=90)
            {
                float phase=unchecked(life-90)/200f;
                float fade=Math.Min((1f-Math.Abs((phase+phase)-1f))*3.5f,1f);
                float angle=(float)(unchecked(200-(life-90))*.125);
                float bounce=(float)(1.0-Math.Cos(angle))*.5f;
                int arrowY=unchecked((int)(bounce*5f)-23+y);
                float alpha=fade*255f;
                result.Add(new(0x2f6228,unchecked(x-3),arrowY,new(0,0,47,38),new(255,255,255,(int)(alpha*opacity)),false));
                result.Add(new(0x2f6008,unchecked(x+11),unchecked(arrowY+10),new(0,0,19,19),new(255,255,255,(int)((bounce*alpha)*opacity)),true));
            }
        }
        return result;
        void Sparkle(int cel,int x,int y,int alpha)
        {
            if(cel<0)return;
            result.Add(new(0x2f62d0,x,y,new(cel*18,0,18,19),new(255,255,255,alpha),true));
        }
    }
}
