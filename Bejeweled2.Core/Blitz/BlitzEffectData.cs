namespace Sexy;

// Native EffectBej3,0x1a0 bytes. Images/manager ownership is supplied by the
// platform binding; constructor0xae248 leaves unassigned bytes untouched.
public sealed class BlitzEffectData(CEffectState storage)
{
    public CEffectState Storage {get;}=storage;
    public BlitzEffectsManagerState? Manager {get;internal set;} // +0x198.
    public object? Image {get;set;} // +0x168; owned when byte+0x19c is nonzero.
    private readonly Dictionary<int,NativeCurveValue> curves=[];
    public NativeCurveValue CurveAt(int offset)
    {if(!curves.TryGetValue(offset,out var curve)){curve=new(Storage.Slice(offset,0x6c));curves.Add(offset,curve);}return curve;}
    public static BlitzEffectData CreateNative(int type,MTRand global)
    {var result=new BlitzEffectData(new(0x1a0));result.ConstructNative(type,global);return result;}

    // AllocEffect0xae774 allocates fresh0x1a0 storage and calls this body.
    // Type2 consumes two global draws; type3 consumes three. No pooling.
    public void ConstructNative(int type,MTRand global)
    {
        Color(0x60,new(0,0,0,255));Color(0x70,new(0,0,0,255));
        CurveAt(0x90).ConstructNative();CurveAt(0xfc).ConstructNative();
        Storage.Int(0x20,-1);Storage.Int(0,type);Storage.Float(0x5c,10000f);
        foreach(int offset in new[]{8,0xc,0x10,0x1c,0x18,0x14,0x30,0x38,0x54,0x58,0x84,0x80})Storage.Int(offset,0);
        foreach(int offset in new[]{0x2c,0x28,0x24,0x50})Storage.Float(offset,1f);
        Storage.Byte(4,0);Storage.Int(0x34,0);Color(0x60,new(255,255,255,255));
        Storage.Byte(0x170,0);Storage.Int(0x174,0);Storage.Float(0x44,1f);Storage.Float(0x4c,1f);
        Storage.Int(0x16c,1);Storage.Int(0x168,0);Storage.Int(0x190,0);Storage.Byte(0x178,0);Storage.Float(0x48,-.01f);
        if(type==2)
        {
            Storage.Int(0x16c,0);Storage.Float(0x44,1f);Storage.Int(0x34,unchecked((int)global.Next())%40);
            float random=BlitzPointData.RandomFloat(global);Storage.Float(0x40,1f);
            Storage.Float(0x48,(float)((double)MathF.Abs(random)*-.009999999776482582d-.004999999888241291d));
        }
        else if(type==3)
        {
            Storage.Int(0x16c,unchecked((int)global.Next())%4+3);
            float dx=(float)(unchecked((int)global.Next())%20)*.1f;dx-=1f;
            Storage.Float(0x14,(float)(((double)dx*480d)*.0009765625d));
            float dy=(float)(unchecked((int)global.Next())%50)*.1f;
            Storage.Float(0x18,(float)(((double)dy*480d)*.0009765625d));Color(0x60,new(255,255,255,255));
        }
        Storage.Byte(0x19c,0);Storage.Byte(0x194,0);
    }
    public void Color(int offset,NativeColor color)
    {Storage.Int(offset,color.R);Storage.Int(offset+4,color.G);Storage.Int(offset+8,color.B);Storage.Int(offset+12,color.A);}
}
