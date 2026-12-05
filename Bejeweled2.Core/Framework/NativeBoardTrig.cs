using System.Buffers.Binary;

namespace Sexy;

// Reused Live Board.SIN_TAB/COS_TAB construction, checked against the original
// table-initialization loop in Board constructor 0x00012838 (0x12a44–0x12b00).
public static class NativeBoardTrig
{
    private static readonly float[] sin=new float[4096],cos=new float[4096];
    static NativeBoardTrig()
    {
        for(int i=0;i<4096;i++)
        {
            double angle=i*3.14159;angle=(angle+angle)*.000244140625;
            sin[i]=(float)Math.Sin(angle);cos[i]=(float)Math.Cos(angle);
        }
    }
    public static float Sin(int index)=>sin[index];
    public static float Cos(int index)=>cos[index];
    public static byte[] CopySinState()=>Copy(sin);
    public static byte[] CopyCosState()=>Copy(cos);
    private static byte[] Copy(float[] source)
    {
        byte[] bytes=new byte[source.Length*4];
        for(int i=0;i<source.Length;i++)BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(i*4,4),BitConverter.SingleToInt32Bits(source[i]));
        return bytes;
    }
}
