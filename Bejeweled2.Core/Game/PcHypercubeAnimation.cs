namespace Sexy;

public readonly record struct PcHypercubePoint(float X,float Y);
// PC x86 Board constructor0x5ad581 (0x5ad8db..0x5ad9b8),
// UpdateHypergem0x5967d0 and Draw0x59df5c (0x59f98e..0x59fd35).
// Rendering geometry only: no game random draws or piece-state mutations.
public sealed class PcHypercubeAnimation
{
    private readonly float[] angle=new float[49],radius=new float[49];
    public PcHypercubePoint[] Points {get;}=new PcHypercubePoint[49];
    public PcHypercubeAnimation()
    {
        for(int row=0;row<7;row++)for(int col=0;col<7;col++)
        {
            int i=row*7+col;float dx=col*14-42,dy=row*14-42;
            angle[i]=(float)((float)Math.Atan2(dy,dx)+6.28318);
            // Ghidra's _logf label at0x59468b is misleading: its callee
            // 0x5e8604 executes FSQRT (0x5e862c), not a logarithm.
            radius[i]=(float)Math.Sqrt(dx*dx+dy*dy);
        }
    }
    public void Update(int tick,float strength=1)
    {
        for(int i=0;i<49;i++)
        {
            float a=angle[i];
            double first=Math.Sin(tick*.04)*Math.Sin((double)a+a+1.570795)*.10000000149011612+1.1;
            float cosine=(float)Math.Cos((float)(a*4.0));
            float size=(float)(Math.Sin(tick*.12)*cosine*.15+first);
            size=(float)((1.0-strength)+(double)strength*size);
            int index=(int)((double)a*4096.0/6.28318)%4096;
            float x=(float)((double)NativeBoardTrig.Cos(index)*radius[i]*size),
                y=(float)((double)NativeBoardTrig.Sin(index)*radius[i]*size);
            Points[i]=new((float)(x+42.0),(float)(y+42.0));
        }
    }
}
