namespace Sexy;

public enum NativePodPass { Pill,Ring,Label }
public readonly record struct NativePodDraw(NativePodPass Pass,int Alpha);

// iOS PodButton geometry, independent of platform bitmap/font ownership.
public sealed class NativePodButton
{
    public int Width,Height; // Widget +0x2c,+0x30
    public NativeSourceRect NormalRect; // +0x98
    public NativePoint RingOffset,PillOffset; // +0x194,+0x1ac
    public NativeSourceRect RingFrame,PillFrame; // +0x19c,+0x1b4
    public NativePoint LabelPosition; // +0x1c4

    // Native 0x00055b90. Metrics are queried by the host's original font.
    // Live's later text-scaling/centering rules are not used here.
    public void ComputeFrames(NativeSourceRect? ring,NativeTextMetrics? label)
    {
        if(ring is not {} image)return;
        int ringX,ringWidth,pillX,pillWidth;
        if(NormalRect.Width<image.Width)
        {
            ringX=RingOffset.X;ringWidth=Width;
            pillX=unchecked(PillOffset.X+(image.Width-NormalRect.Width)/2);
            pillWidth=unchecked(Width-(image.Width-NormalRect.Width));
        }
        else
        {
            ringX=unchecked(RingOffset.X+(NormalRect.Width-image.Width)/2);
            ringWidth=unchecked(Width-(NormalRect.Width-image.Width));
            pillX=PillOffset.X;pillWidth=Width;
        }
        RingFrame=new(ringX,unchecked(RingOffset.Y+(Height-image.Height)/2),ringWidth,image.Height);
        PillFrame=new(pillX,unchecked(PillOffset.Y+(Height-NormalRect.Height)/2),pillWidth,NormalRect.Height);
        if(label is {} text)
            LabelPosition=new(unchecked(pillX+(pillWidth-text.Width)/2),
                unchecked(PillFrame.Y+(unchecked(NormalRect.Height-1+text.Ascent)-text.Ascent/6)/2));
    }

    // Complete native 0x0005636c call gates and alpha arithmetic. Virtual
    // pill/ring drawing and label-color/font access are host services.
    public static IReadOnlyList<NativePodDraw> BuildDraws(float opacity,bool pressed,bool hasLabel,bool hasFont)
    {
        int alpha=(int)(opacity*255f),ringAlpha=pressed?alpha:(int)(opacity*127f);
        var result=new List<NativePodDraw>(3);
        if(alpha!=0)result.Add(new(NativePodPass.Pill,alpha));
        if(ringAlpha!=0)result.Add(new(NativePodPass.Ring,ringAlpha));
        if(hasLabel && hasFont && alpha!=0)result.Add(new(NativePodPass.Label,alpha));
        return result;
    }
}
