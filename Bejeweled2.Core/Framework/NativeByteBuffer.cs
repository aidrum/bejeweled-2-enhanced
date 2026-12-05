using System.Buffers.Binary;

namespace Sexy;

// Byte-aligned regions of native Buffer. Bit-packed payloads are separate.
public sealed class NativeByteBufferReader(byte[] data)
{
    public int Position {get;private set;}
    // 0x0010a3b8 / 0x0010a484: EOF supplies zero without advancing.
    public byte Byte()=>Position<data.Length?data[Position++]:(byte)0;
    public int Long()=>unchecked((int)((uint)Byte()|((uint)Byte()<<8)|((uint)Byte()<<16)|((uint)Byte()<<24)));
    public long LongLong()=>unchecked((long)((ulong)(uint)Long()|((ulong)(uint)Long()<<32)));
    public double Double()=>BitConverter.Int64BitsToDouble(LongLong());
    // Complete byte-aligned 0x0010a7fc. The prefix counts UTF-32 units, not
    // bytes. Preserve signed count, invalid-sequence stop and consumed bytes.
    public NativeWideString WideString()
    {
        int count=unchecked((short)(Byte()|(Byte()<<8)));var units=new List<uint>();
        while(units.Count<count && Position<data.Length)
        {
            byte first=data[Position];uint unit=first;int extra=0;uint minimum=0;
            if((first&0x80)!=0)
            {
                if((first&0xe0)==0xc0){extra=1;unit&=0x1f;minimum=0x80;}
                else if((first&0xf0)==0xe0){extra=2;unit&=0xf;minimum=0x800;}
                else if((first&0xf8)==0xf0){extra=3;unit&=7;minimum=0x10000;}
                else if((first&0xfc)==0xf8){extra=4;unit&=3;minimum=0x200000;}
                else break;
                if(data.Length-Position<=extra)break;
                bool valid=true;
                for(int i=1;i<=extra;i++)
                {byte next=data[Position+i];if((next&0xc0)!=0x80){valid=false;break;}unit=(unit<<6)|(uint)(next&0x3f);}
                if(!valid || unit<minimum)break;
            }
            if(unchecked(unit-0xd800u)<0x800u || unit is 0xfffe or 0xffff)break;
            units.Add(unit);Position=unchecked(Position+extra+1);
        }
        return new(units);
    }
}

public sealed class NativeByteBufferWriter
{
    private readonly List<byte> data=[];
    public void Byte(byte value)=>data.Add(value);
    public void Long(int value)
    {Span<byte> bytes=stackalloc byte[4];BinaryPrimitives.WriteInt32LittleEndian(bytes,value);foreach(byte b in bytes)data.Add(b);}
    public void LongLong(long value)
    {Span<byte> bytes=stackalloc byte[8];BinaryPrimitives.WriteInt64LittleEndian(bytes,value);foreach(byte b in bytes)data.Add(b);}
    public void Double(double value)=>LongLong(BitConverter.DoubleToInt64Bits(value));
    // Complete 0x00109ce0. Length wraps at 16 bits; the native loop still
    // writes every original unit. Values >= 0x110000 emit no bytes.
    public void WideString(NativeWideString text)
    {
        int length=text.Length;Byte(unchecked((byte)length));Byte(unchecked((byte)(length>>8)));
        foreach(uint unit in text.Units.Span)
        {
            if(unit<0x80)Byte((byte)unit);
            else if(unit<0x800){Byte((byte)(0xc0|(unit>>6)));Continuation(unit);}
            else if(unit<0x10000){Byte((byte)(0xe0|(unit>>12)));Continuation(unit>>6);Continuation(unit);}
            else if(unit<0x110000){Byte((byte)(0xf0|(unit>>18)));Continuation(unit>>12);Continuation(unit>>6);Continuation(unit);}
        }
        void Continuation(uint unit)=>Byte((byte)(0x80|(unit&0x3f)));
    }
    public byte[] ToArray()=>data.ToArray();
}
