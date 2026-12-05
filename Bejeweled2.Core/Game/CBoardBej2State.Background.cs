namespace Sexy;

public sealed partial class CBoardBej2State
{
    // Original 7x7 background vertices at +0x34fc, each seven float words.
    public CEffectState BackgroundMesh {get;}=new(49*28);

    // Mesh-initialization region of constructor 0x00085cf4, entry 0x00086064
    // through 0x000861b0. Do not replace the original UV divisor or angles
    // with image-size guesses; rendering uses these native coordinates.
    public void InitializeBackgroundMesh()
    {
        for(int row=0;row<7;row++)for(int col=0;col<7;col++)
        {
            int at=(row*7+col)*28;float x=col*14,y=row*14;
            BackgroundMesh.Float(at,x);BackgroundMesh.Float(at+4,y);
            BackgroundMesh.Float(at+8,(x/84f)/40f);BackgroundMesh.Float(at+12,y/84f);
            float dx=x-42f,dy=y-42f;
            BackgroundMesh.Float(at+16,(float)(Math.Atan2(dy,dx)+6.28318));
            BackgroundMesh.Float(at+20,MathF.Sqrt(dx*dx+dy*dy));BackgroundMesh.Float(at+24,1f);
        }
    }

    // ARMv7 0x00061578, complete original background warp update. Shared
    // lookup tables come from the native Board initializer, not live trig.
    public void UpdateBackground()
    {
        for(int i=0;i<49;i++)
        {
            int at=i*28;float angle=BackgroundMesh.Float(at+16),radius=BackgroundMesh.Float(at+20);
            double wave=1.1+(Math.Sin(Tick*.04)*Math.Sin((double)(angle+angle)+1.570795))*(double).1f;
            wave+=(Math.Cos(angle*4f)*Math.Sin(Tick*.12))*.15;
            float scale=(float)wave;
            scale=scale*Field3494+(1f-Field3494);
            BackgroundMesh.Float(at+24,scale);
            int index=(int)((double)(angle*4096f)/6.28318)%4096;
            BackgroundMesh.Float(at,(NativeBoardTrig.Cos(index)*radius)*scale+42f);
            BackgroundMesh.Float(at+4,(NativeBoardTrig.Sin(index)*radius)*scale+42f);
        }
    }
}
