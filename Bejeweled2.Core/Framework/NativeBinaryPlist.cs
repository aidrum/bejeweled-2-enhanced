using System.Buffers.Binary;
using System.Text;

namespace Sexy;

public readonly record struct NativePlistUid(ulong Value);
public readonly record struct NativePlistDate(double SecondsSince2001);

// Platform format adapter for Apple's binary property lists. The input
// preparer's tools/prepare-input.mjs already reads this same object/trailer
// layout. Game fields/classes are encoded separately by their native coders.
public static class NativeBinaryPlist
{
    public static object? Read(byte[] bytes)
    {
        if(bytes.Length<40||!bytes.AsSpan(0,8).SequenceEqual("bplist00"u8))throw new InvalidDataException("Not a binary property list.");
        int trailer=bytes.Length-32,offsetWidth=bytes[trailer+6],referenceWidth=bytes[trailer+7];
        int count=checked((int)UInt(trailer+8,8)),top=checked((int)UInt(trailer+16,8)),table=checked((int)UInt(trailer+24,8));
        var cache=new Dictionary<int,object?>();return Object(top);
        ulong UInt(int position,int width)
        {
            if(width<1||width>8||position<0||position>bytes.Length-width)throw new InvalidDataException("Invalid property-list integer.");
            ulong value=0;for(int i=0;i<width;i++)value=(value<<8)|bytes[position+i];return value;
        }
        object? Object(int index)
        {
            if(cache.TryGetValue(index,out var old))return old;
            if(index<0||index>=count)throw new InvalidDataException("Invalid property-list reference.");
            int p=checked((int)UInt(checked(table+index*offsetWidth),offsetWidth));
            byte marker=bytes[p++];int kind=marker>>4,length=marker&15;
            if(length==15&&kind>=4&&kind!=8)
            {
                int integer=bytes[p++];if((integer>>4)!=1||(integer&15)>3)throw new InvalidDataException("Invalid property-list length.");
                int width=1<<(integer&15);length=checked((int)UInt(p,width));p+=width;
            }
            object? value;
            switch(kind)
            {
                case 0:value=marker==9?true:marker==8?false:null;break;
                case 1:
                    if(length>3)throw new InvalidDataException("Unsupported property-list integer width.");
                    value=unchecked((long)UInt(p,1<<length));break;
                case 2:value=length==2?(double)BitConverter.Int32BitsToSingle(unchecked((int)UInt(p,4))):
                    length==3?BitConverter.Int64BitsToDouble(unchecked((long)UInt(p,8))):throw new InvalidDataException("Invalid property-list real.");break;
                case 3:value=new NativePlistDate(BitConverter.Int64BitsToDouble(unchecked((long)UInt(p,8))));break;
                case 4:value=bytes.AsSpan(p,length).ToArray();break;
                case 5:value=Encoding.ASCII.GetString(bytes,p,length);break;
                case 6:value=Encoding.BigEndianUnicode.GetString(bytes,p,checked(length*2));break;
                case 8:value=new NativePlistUid(UInt(p,length+1));break;
                case 10:
                case 12:
                    var array=new List<object?>();cache.Add(index,array);
                    for(int i=0;i<length;i++)array.Add(Object(checked((int)UInt(checked(p+i*referenceWidth),referenceWidth))));
                    return array;
                case 13:
                    var dictionary=new Dictionary<string,object?>(StringComparer.Ordinal);cache.Add(index,dictionary);
                    for(int i=0;i<length;i++)
                    {
                        string key=(string)Object(checked((int)UInt(checked(p+i*referenceWidth),referenceWidth)))!;
                        dictionary.Add(key,Object(checked((int)UInt(checked(p+(length+i)*referenceWidth),referenceWidth))));
                    }
                    return dictionary;
                default:throw new InvalidDataException($"Unsupported property-list marker0x{marker:x2}.");
            }
            cache.Add(index,value);return value;
        }
    }

    public static byte[] Write(object? root)
    {
        var values=new List<(object? Value,int[] Children)>();int top=Add(root),referenceWidth=Width(unchecked((ulong)values.Count-1));
        using var stream=new MemoryStream();stream.Write("bplist00"u8);var offsets=new List<ulong>();
        foreach(var entry in values)
        {
            offsets.Add(unchecked((ulong)stream.Position));var value=entry.Value;
            switch(value)
            {
                case null:stream.WriteByte(0);break;
                case bool boolean:stream.WriteByte(boolean?(byte)9:(byte)8);break;
                case NativePlistUid uid:
                    int uidWidth=Width(uid.Value);stream.WriteByte(unchecked((byte)(0x80+uidWidth-1)));UInt(uid.Value,uidWidth);break;
                case NativePlistDate date:stream.WriteByte(0x33);UInt(unchecked((ulong)BitConverter.DoubleToInt64Bits(date.SecondsSince2001)),8);break;
                case float number:stream.WriteByte(0x22);UInt(unchecked((uint)BitConverter.SingleToInt32Bits(number)),4);break;
                case double number:stream.WriteByte(0x23);UInt(unchecked((ulong)BitConverter.DoubleToInt64Bits(number)),8);break;
                case int number:Integer(unchecked((ulong)(long)number));break;
                case long number:Integer(unchecked((ulong)number));break;
                case ulong number:Integer(number);break;
                case string text:
                    bool ascii=text.All(c=>c<128);Length(ascii?5:6,text.Length);stream.Write((ascii?Encoding.ASCII:Encoding.BigEndianUnicode).GetBytes(text));break;
                case byte[] data:Length(4,data.Length);stream.Write(data);break;
                case Dictionary<string,object?> dictionary:
                    Length(13,dictionary.Count);foreach(int child in entry.Children)UInt(unchecked((ulong)child),referenceWidth);break;
                case IReadOnlyList<object?> array:
                    Length(10,array.Count);foreach(int child in entry.Children)UInt(unchecked((ulong)child),referenceWidth);break;
                default:throw new InvalidDataException($"Unsupported property-list value {value.GetType()}.");
            }
        }
        ulong table=unchecked((ulong)stream.Position);int offsetWidth=Width(table);
        foreach(ulong offset in offsets)UInt(offset,offsetWidth);
        stream.Write(new byte[6]);stream.WriteByte(unchecked((byte)offsetWidth));stream.WriteByte(unchecked((byte)referenceWidth));
        UInt(unchecked((ulong)values.Count),8);UInt(unchecked((ulong)top),8);UInt(table,8);return stream.ToArray();

        int Add(object? value)
        {
            int index=values.Count;values.Add((value,[]));int[] children=[];
            if(value is Dictionary<string,object?> map)children=map.Keys.Select(k=>Add(k)).Concat(map.Values.Select(Add)).ToArray();
            else if(value is IReadOnlyList<object?> array)children=array.Select(Add).ToArray();
            values[index]=(value,children);return index;
        }
        void UInt(ulong number,int width){Span<byte> data=stackalloc byte[8];BinaryPrimitives.WriteUInt64BigEndian(data,number);stream.Write(data[(8-width)..]);}
        void Integer(ulong number){int width=Width(number);stream.WriteByte(unchecked((byte)(0x10+Power(width))));UInt(number,width);}
        void Length(int kind,int length){if(length<15)stream.WriteByte(unchecked((byte)(kind*16+length)));else{stream.WriteByte(unchecked((byte)(kind*16+15)));Integer(unchecked((ulong)length));}}
    }
    private static int Width(ulong value)=>value<=byte.MaxValue?1:value<=ushort.MaxValue?2:value<=uint.MaxValue?4:8;
    private static int Power(int width)=>width==1?0:width==2?1:width==4?2:3;
}
