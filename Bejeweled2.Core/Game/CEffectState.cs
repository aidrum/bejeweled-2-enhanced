using System.Buffers.Binary;

namespace Sexy;

// Native plain effect storage. Preserve explicit widths until each effect's
// update/draw fields have been identified; CLR ownership replaces native new.
public sealed class CEffectState
{
    private readonly Memory<byte> data;
    public CEffectState(int size){data=new byte[size];}
    private CEffectState(Memory<byte> data){this.data=data;}
    internal CEffectState Slice(int offset,int size)=>new(data.Slice(offset,size));
    public int Int(int offset)=>BinaryPrimitives.ReadInt32LittleEndian(data.Span.Slice(offset,4));
    public void Int(int offset,int value)=>BinaryPrimitives.WriteInt32LittleEndian(data.Span.Slice(offset,4),value);
    public float Float(int offset)=>BitConverter.Int32BitsToSingle(Int(offset));
    public void Float(int offset,float value)=>Int(offset,BitConverter.SingleToInt32Bits(value));
    public double Double(int offset)=>BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(data.Span.Slice(offset,8)));
    public void Double(int offset,double value)=>BinaryPrimitives.WriteInt64LittleEndian(data.Span.Slice(offset,8),BitConverter.DoubleToInt64Bits(value));
    public byte Byte(int offset)=>data.Span[offset];
    public void Byte(int offset,byte value)=>data.Span[offset]=value;
    public byte[] CopyNativeState()=>data.ToArray();

    // ARMv7 0x0000fb9c, size 0x7c. Other unassigned words retain zeroed storage.
    public static CEffectState CreateParticle()
    {
        var effect=new CEffectState(0x7c);
        effect.Int(4,255);effect.Int(8,255);effect.Int(12,255);effect.Int(16,255);
        effect.Float(0x30,1f);effect.Int(0x24,1);
        return effect;
    }
}
