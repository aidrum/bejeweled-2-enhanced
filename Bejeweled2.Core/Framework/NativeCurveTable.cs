namespace Sexy;

public readonly record struct NativeCurvePoint(float X,float Y,float AngleDegrees);

public static class NativeCurveTable
{
    // CurvedVal::GenerateTable0x1937c. Original B-spline sampling, gaps and
    // clipping are preserved. Writes do not initialize otherwise untouched
    // cells, and final explicit control-point writes bypass clipping.
    public static void Generate(IReadOnlyList<NativeCurvePoint> points,float[] destination,bool noClip)
    {
        var spline=new NativeBSpline();foreach(var point in points)spline.AddPoint(point.X,point.Y);spline.CalculateSpline();
        bool first=true;int previous=0;float previousY=0f,scale=destination.Length-1;
        for(int segment=1;segment<points.Count;segment++)
        {
            int begin=(int)((double)(points[segment-1].X*scale)+.5),end=(int)((double)(points[segment].X*scale)+.5);
            for(int sample=begin;sample<=end;sample++)
            {
                float time=(float)(sample-begin)/(float)(end-begin)+(float)(segment-1);
                float y=spline.GetYPoint(time),x=spline.GetXPoint(time);
                int index=(int)((double)(x*scale)+.5);
                if(index<previous||index>end)continue;
                if(!first)
                {
                    if(index>previous+1)
                    {
                        float span=index-previous;
                        for(int i=previous;i<=index;i++)
                        {
                            float percent=(float)(i-previous)/span,value=y*percent+(1f-percent)*previousY;
                            destination[i]=noClip?value:Clip(value);
                        }
                    }
                    else destination[index]=noClip?y:Clip(y);
                }
                previousY=y;first=false;previous=index;
            }
        }
        foreach(var point in points)destination[(int)((double)(point.X*scale)+.5)]=point.Y;
    }
    private static float Clip(float value){if(value<0f)value=0f;if(value>1f)value=1f;return value;}
}
