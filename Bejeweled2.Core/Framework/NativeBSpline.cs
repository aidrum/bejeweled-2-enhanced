namespace Sexy;

// EquationSystem ctor0x19bd9c / Solve0x19b5d4. The native solver mutates the
// augmented matrix. Preserve pivot selection, descending elimination columns,
// ascending back-substitution sums and separate single-precision operations.
public sealed class NativeEquationSystem
{
    public int RowSize {get;}
    public float[] Equations {get;}
    public float[] Solution {get;}
    public NativeEquationSystem(int variables)
    {RowSize=variables+1;Equations=new float[RowSize*variables];Solution=new float[variables];}
    public void Solve()
    {
        int n=RowSize-1;
        for(int i=0;i<n;i++)
        {
            int pivot=i;
            for(int row=i+1;row<n;row++)if(MathF.Abs(Equations[pivot*RowSize+i])<MathF.Abs(Equations[row*RowSize+i]))pivot=row;
            for(int col=0;col<RowSize;col++)
                (Equations[i*RowSize+col],Equations[pivot*RowSize+col])=(Equations[pivot*RowSize+col],Equations[i*RowSize+col]);
            for(int row=i+1;row<n;row++)
            {
                float factor=Equations[row*RowSize+i]/Equations[i*RowSize+i];
                if(factor!=0f)for(int col=n;col>=i;col--)
                    Equations[row*RowSize+col]=Equations[row*RowSize+col]-factor*Equations[i*RowSize+col];
            }
        }
        for(int row=n-1;row>=0;row--)
        {
            float sum=0f;for(int col=row+1;col<n;col++)sum=sum+Equations[row*RowSize+col]*Solution[col];
            Solution[row]=(Equations[row*RowSize+n]-sum)/Equations[row*RowSize+row];
        }
    }
}

// Original BSpline0x19b588 family. C# lists/arrays replace vector ownership;
// this is the target's equation system and polynomial, not an alternate spline.
public sealed class NativeBSpline
{
    public List<float> XPoints {get;}=[]; // +0
    public List<float> YPoints {get;}=[]; // +0xc
    public float[] ArcLengths {get;private set;}=[]; // +0x18
    public float[] XCoefficients {get;private set;}=[]; // +0x24
    public float[] YCoefficients {get;private set;}=[]; // +0x30
    public void AddPoint(float x,float y){XPoints.Add(x);YPoints.Add(y);} // 0x19b9a0

    // 0x19c2b0. Arc lengths are recomputed both before and after coefficients.
    public void CalculateSpline(bool linear=false)
    {
        CalculateArcLengths();
        XCoefficients=Calculate(XPoints,XCoefficients,linear);YCoefficients=Calculate(YPoints,YCoefficients,linear);
        CalculateArcLengths();
    }
    private void CalculateArcLengths() // 0x19b8bc
    {
        ArcLengths=new float[Math.Max(0,XPoints.Count-1)];
        for(int i=0;i<ArcLengths.Length;i++)
        {float x=XPoints[i+1]-XPoints[i],y=YPoints[i+1]-YPoints[i];ArcLengths[i]=MathF.Sqrt(y*y+x*x);}
    }
    private static float[] Calculate(List<float> points,float[] previous,bool linear)
    {
        if(points.Count<2)return previous;
        int segments=points.Count-1;
        if(linear) // 0x19bca4
        {
            var result=new float[segments*4];
            for(int i=0;i<segments;i++){result[i*4+2]=points[i+1]-points[i];result[i*4+3]=points[i];}
            return result;
        }
        // CalculateSplinePrv0x19bf18, including clamped end derivatives.
        var equations=new NativeEquationSystem(segments*4);int row=0,stride=equations.RowSize;
        void Coefficient(int col,float value)=>equations.Equations[row*stride+col]=value;
        void Constant(float value)=>equations.Equations[row*stride+stride-1]=value;
        Coefficient(2,1f);row++;
        for(int i=0;i<segments;i++)
        {
            int col=i*4;Coefficient(col+3,1f);Constant(points[i]);row++;
            Coefficient(col,1f);Coefficient(col+1,1f);Coefficient(col+2,1f);Constant(points[i+1]-points[i]);row++;
            Coefficient(col,3f);Coefficient(col+1,2f);Coefficient(col+2,1f);
            if(i<segments-1)Coefficient(col+6,-1f);row++;
            if(i<segments-1){Coefficient(col,6f);Coefficient(col+1,2f);Coefficient(col+5,-2f);row++;}
        }
        equations.Solve();return equations.Solution;
    }
    public float GetXPoint(float time)=>GetPoint(time,XCoefficients); // 0x19ba44
    public float GetYPoint(float time)=>GetPoint(time,YCoefficients); // 0x19bb74
    private float GetPoint(float time,float[] coefficients)
    {
        int segment=(int)MathF.Floor(time);
        if(segment<0){segment=0;time=0f;}
        else if(segment>=XPoints.Count-1){segment=XPoints.Count-2;time=XPoints.Count-1;}
        float t=time-segment,square=t*t,cube=square*t;int offset=segment*4;
        return square*coefficients[offset+1]+cube*coefficients[offset]+t*coefficients[offset+2]+coefficients[offset+3];
    }
}
