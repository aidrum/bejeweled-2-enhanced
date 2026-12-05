namespace Sexy;

public readonly record struct NativeHermitePoint(float X,float Value,float Derivative);

// Native CurveCacheRecord: 8192 float table values, Hermite point/piece vectors
// at+0x8000/+0x800c and built byte+0x8018. Cache creation/encoded parsing is a
// separate operation; inputs here are native cache data, not sampled substitutes.
public sealed class NativeCurveCache
{
    public float[] Table {get;}=new float[8192];
    public List<NativeHermitePoint> Points {get;}=[];
    public string SourceDefinition {get;internal set;}=""; // native +0x801c
    private readonly List<float[]> coefficients=[];
    public bool IsBuilt {get;private set;}
    public float[][] CopyCoefficients()=>coefficients.Select(c=>(float[])c.Clone()).ToArray();
    public void Rebuild()=>IsBuilt=false;

    // Inlined SexyMathHermite BuildCurve/CreatePiece in ARMv7 0x1b0c4.
    private bool Build()
    {
        coefficients.Clear();if(Points.Count<2)return false;
        for(int index=0;index<Points.Count-1;index++)
        {
            float[,] divided=new float[4,4];float[] x=new float[4];
            for(int i=0;i<2;i++)
            {
                int row=i*2;var point=Points[index+i];x[row]=point.X;x[row+1]=point.X;
                divided[row,0]=point.Value;divided[row+1,0]=point.Value;divided[row+1,1]=point.Derivative;
                if(i!=0)divided[row,1]=(divided[row,0]-divided[row-1,0])/(x[row]-x[row-1]);
            }
            for(int row=2;row<4;row++)for(int col=2;col<=row;col++)
                divided[row,col]=(divided[row,col-1]-divided[row-1,col-1])/(x[row]-x[row-col]);
            coefficients.Add([divided[0,0],divided[1,1],divided[2,2],divided[3,3]]);
        }
        return true;
    }

    // Native inlined Hermite Evaluate/EvaluatePiece0x1b0c4. Keep explicit
    // single-precision product/add order; do not use a generic spline library.
    public float EvaluateHermite(float input)
    {
        if(!IsBuilt){if(!Build())return 0f;IsBuilt=true;}
        int index=0;
        if(!(input<Points[1].X))
        {
            index=1;
            while(index<coefficients.Count&&Points[index+1].X<=input)index++;
            if(index==coefficients.Count)return Points[^1].Value;
        }
        var c=coefficients[index];float a=input-Points[index].X,b=input-Points[index+1].X;
        float result=a*c[1]+c[0],square=a*a;
        result=square*c[2]+result;
        return result+(square*b)*c[3];
    }
}
