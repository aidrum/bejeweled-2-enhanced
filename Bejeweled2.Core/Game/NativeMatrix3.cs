namespace Sexy;

// SexyTransform2D, 0x00168c88/0x00168d58/0x00168e28. Keep the complete
// three-term products: the native implementation does not simplify affine rows.
public sealed class NativeMatrix3
{
    public float[] Values {get;}=[1,0,0,0,1,0,0,0,1];
    public Func<float,float> Sin {get;init;}=MathF.Sin;
    public Func<float,float> Cos {get;init;}=MathF.Cos;
    private void PreMultiply(float[] operation)
    {
        var output=new float[9];
        for(int row=0;row<3;row++)for(int col=0;col<3;col++)
            output[row*3+col]=((0f+operation[row*3]*Values[col])+operation[row*3+1]*Values[col+3])+operation[row*3+2]*Values[col+6];
        output.CopyTo(Values,0);
    }
    public void Translate(float x,float y)=>PreMultiply([1,0,x,0,1,y,0,0,1]);
    public void Scale(float x,float y)=>PreMultiply([x,0,0,0,y,0,0,0,1]);
    public void Rotate(float angle)
    {
        float sine=Sin(angle),cosine=Cos(angle);
        PreMultiply([cosine,sine,0,-sine,cosine,0,0,0,1]);
    }
}
