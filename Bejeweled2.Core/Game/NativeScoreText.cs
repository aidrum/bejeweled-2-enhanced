namespace Sexy;

public readonly record struct NativeTextMetrics(int Width, int Ascent, int Height);
public readonly record struct NativeTextDraw(string Text, int X, int Y, NativeColor Color);

// Sexy::Points, ARMv7 constructor 0x00018da8 (forwarder 0x00019058).
// Font measurement is supplied by the original bitmap font in the host.
public sealed class NativeScoreText
{
    public string Text { get; }
    public int X, Y, Width, Height; // Widget +0x24..+0x30
    public int Life, StartLife; // +0x7c,+0x80
    public NativeColor Color; // +0x8c
    public float Scale, DestScale, ScaleAdd, ScaleDampening, ScaleDifferenceMult;

    public NativeScoreText(string text, int x, int y, int life, int justification,
        NativeColor color, int appWidth, NativeTextMetrics metrics)
    {
        Text=text;Life=life;StartLife=life;Color=color;
        Width=metrics.Width;Height=metrics.Height;
        if(justification==0)x=unchecked(x-Width/2);
        else if(justification==1)x=unchecked(x-Width);
        if(x<0)x=2;
        else if(unchecked(x+Width)>=appWidth)x=unchecked(appWidth-Width-2);
        X=x;Y=unchecked(y-metrics.Ascent);
    }

    // Points::Draw 0x00018cc0. The caller supplies widget translation; this
    // routine does not issue a scale operation for the retained scale fields.
    // The stored color alpha is replaced by the original life-based alpha.
    public NativeTextDraw Draw(int fontAscent)
    {
        double alpha=Math.Min(unchecked(StartLife-Life)*.125,Life/18.0);
        int value=alpha>1?255:(int)(alpha*255.0);
        return new(Text,0,unchecked(fontAscent+1),new(Color.R,Color.G,Color.B,value));
    }
}

public sealed partial class CBoardBej2State
{
    public List<NativeScoreText> ScoreTexts { get; }=[]; // +0x33e4 vector
    public Func<string,NativeTextMetrics>? MeasureScoreText;
    public int ScoreTextAppWidth=320;

    // DoUpdate 0x0007e95c..0x0007ed28, including ordered erasure at 0x0007f7bc.
    public void UpdateScoreTexts(int fontAscent)
    {
        for(int i=0;i<ScoreTexts.Count;)
        {
            NativeScoreText text=ScoreTexts[i];
            if(Tick%3==0)
            {
                DirtyRequests=unchecked(DirtyRequests+1);
                if(text.Y>unchecked(fontAscent/2+2))text.Y=unchecked(text.Y-1);
            }
            float difference=text.DestScale-text.Scale;
            float change=text.ScaleDifferenceMult*difference;
            change=text.ScaleAdd+change;
            text.ScaleAdd=change*text.ScaleDampening;
            text.Scale=text.Scale+text.ScaleAdd;
            DirtyRequests=unchecked(DirtyRequests+1);
            text.Life=unchecked(text.Life-1);
            if(text.Life<=0)
            {
                ScoreTexts.RemoveAt(i);
                DirtyRequests=unchecked(DirtyRequests+1);
            }
            else i++;
        }
    }
}
