using System.Buffers.Binary;

namespace Sexy;

// Plain gem object allocated with size 0xdc by CBoardBej2, with no vtable.
// Named members below are established by original construction/grid operations.
public sealed partial class CPieceBej2
{
    private readonly byte[] data = new byte[0xdc];
    public int Color { get => Int(0); set => Int(0, value); }
    public float X { get => Float(4); set => Float(4, value); }
    public float Y { get => Float(8); set => Float(8, value); }
    public int Col { get => Int(0x10); set => Int(0x10, value); }
    public int Row { get => Int(0x14); set => Int(0x14, value); }

    // ARMv7 0x000aaea4. Only the native constructor's assigned fields are listed;
    // managed storage also starts with zero for fields set by later native paths.
    public CPieceBej2()
    {
        int[] zeroWords = [0,0x68,0x6c,0x58,0x10,0x14,0x7c,0x80,0x74,0xa0,
            0xa4,0xa8,0xac,0x5c,0x78,0xb8,0xbc,4,8,0xc,0x1c,0x18,0x20,0x24,
            0x28,0x90,0x94,0x98,0x30,0xc0];
        foreach (int offset in zeroWords) Int(offset, 0);
        foreach (int offset in new[] {0x70,0x9c,0x8c,0x2c}) Byte(offset, 0);
        Int(0x60, -1);
    }

    public int Int(int offset) => BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(offset,4));
    public void Int(int offset, int value) => BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(offset,4), value);
    public float Float(int offset) => BitConverter.Int32BitsToSingle(Int(offset));
    public void Float(int offset, float value) => Int(offset, BitConverter.SingleToInt32Bits(value));
    public double Double(int offset) => BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(offset,8)));
    public void Double(int offset,double value) => BinaryPrimitives.WriteInt64LittleEndian(data.AsSpan(offset,8),BitConverter.DoubleToInt64Bits(value));
    public byte Byte(int offset) => data[offset];
    public void Byte(int offset, byte value) => data[offset] = value;
    public byte[] CopyNativeState() => (byte[])data.Clone();
}
