namespace Sexy;

// Native ColorCycle0xae030/0xae000/0xadcb8. Scalar fields share the original
// 0x30-byte layout; only vector ownership is managed. The owner's startup
// palette is supplied explicitly, not taken from the board's distinct palette.
public sealed class NativeColorCycle(CEffectState storage,List<NativeColor> colors)
{
    public CEffectState Storage {get;}=storage;
    public List<NativeColor> Colors {get;}=colors;
    public void Initialize(IReadOnlyList<NativeColor> defaults)
    {
        Storage.Int(0,0);Storage.Int(4,0);Storage.Int(8,0);Storage.Int(12,255);
        Storage.Int(0x24,0);Storage.Int(0x28,0);Storage.Int(0x2c,0);Colors.Clear();Colors.AddRange(defaults);
        Storage.Float(0x18,0);Storage.Float(0x10,0);Storage.Byte(0x20,1);Storage.Float(0x1c,1);Storage.Float(0x14,1);
    }
    public void SetPosition(float position) // Complete0xae000, including the following Update.
    {while(position>=1f)position-=1f;Storage.Float(0x10,position);Update();}
    public void Update() // Complete0xadcb8.
    {
        float speed=Storage.Float(0x14);if(speed==0f)return;
        int count=Colors.Count;if(count==0){Write(new(0,0,0,0));return;}
        if(count==1){Write(Colors[0]);return;}
        float advance=speed*.01f;float position=Storage.Float(0x10)+advance;Storage.Float(0x10,position);
        bool loop=Storage.Byte(0x20)!=0;
        if(position>=1f)
        {
            if(!loop){Storage.Float(0x10,1f);Write(Colors[^1]);return;}
            do{position-=1f;}while(position>=1f);Storage.Float(0x10,position);
        }
        float scaled=position*(float)unchecked((uint)count);int index=Word(scaled),next=unchecked(index+1)%count;
        if(!loop && next<index)next=index;
        NativeColor a=Colors[index],b=Colors[next];float weight=scaled-(float)index,inverse=1f-weight;
        float Blend(int x,int y){float right=(float)y*weight,left=inverse*(float)x;return right+left;}
        int red=Word(Blend(a.R,b.R)),green=Word(Blend(a.G,b.G)),blue=Word(Blend(a.B,b.B));
        int alpha=Word(Blend(a.A,b.A)*Storage.Float(0x1c));
        float brightness=Storage.Float(0x18);
        if(brightness!=0f)
        {
            int shift=Word(brightness*255f);
            int Adjust(int value){int sum=unchecked(value+shift);return shift<1?Math.Max(sum,0):Math.Min(sum,255);}
            red=Adjust(red);green=Adjust(green);blue=Adjust(blue);
        }
        Write(new(red,green,blue,alpha));
    }
    private void Write(NativeColor color){Storage.Int(0,color.R);Storage.Int(4,color.G);Storage.Int(8,color.B);Storage.Int(12,color.A);}
    private static int Word(float value)
    {if(float.IsNaN(value))return 0;if(value>=2147483648f)return int.MaxValue;if(value<=-2147483648f)return int.MinValue;return unchecked((int)value);}
}
