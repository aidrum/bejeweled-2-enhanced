namespace Sexy;

// InterfaceButton's motion/opacity state. The shared widget owns geometry,
// visibility and base-button updates; the original interpolators live here.
public sealed class NativeInterfaceButtonMotion
{
    public int X,Y,Width,Height,ParentWidth,ParentHeight;
    public bool Visible=true;
    public int TransitionDuration,TransitionTick; // +0xfc,+0x100
    public float Opacity=1; // +0x18c
    public NativeKeyInterpolator<NativePoint> Position {get;}=NativeKeyInterpolators.Point(); // +0x104
    public NativeKeyInterpolator<float> Alpha {get;}=NativeKeyInterpolators.Float(); // +0x148
    public bool Busy=>!Position.Empty; // 0x0005b5a0

    // 0x0005b690 clears position and clock; opacity interpolation is retained.
    public void ResetTransition(){Position.Clear();TransitionTick=0;TransitionDuration=0;}

    // 0x0005b838. Live's SlideIn provides the source names; native seconds use
    // a single-precision multiplication by 100 followed by truncation.
    public void SlideIn(int direction,float startSeconds,float endSeconds)
    {
        NativePoint target=new(X,Y),outside=direction switch
        {
            0=>new(ParentWidth,Y),1=>new(unchecked(-Width),Y),
            2=>new(X,unchecked(-Height)),3=>new(X,ParentHeight),_=>target
        };
        int end=(int)(endSeconds*100f),start=(int)(startSeconds*100f);
        Alpha.Clear();Position.Clear();Position.SetKey(start,outside,false,true);Position.SetKey(end,target,true,true);
        TransitionTick=0;Opacity=1;TransitionDuration=end;Visible=true;
    }

    // 0x0005b76c / 0x0005b6b4. FadeOut retains current visibility.
    public void FadeIn(float startSeconds,float endSeconds)=>Fade(true,startSeconds,endSeconds);
    public void FadeOut(float startSeconds,float endSeconds)=>Fade(false,startSeconds,endSeconds);
    private void Fade(bool fadeIn,float startSeconds,float endSeconds)
    {
        int end=(int)(endSeconds*100f),start=(int)(startSeconds*100f);
        Position.Clear();Alpha.Clear();Alpha.SetKey(start,fadeIn?0f:1f,false,true);Alpha.SetKey(end,fadeIn?1f:0f,false,true);
        Opacity=fadeIn?0f:1f;TransitionTick=0;TransitionDuration=end;
        if(fadeIn)Visible=true;
    }

    // 0x0005b5bc. The target clears position one update after reaching the
    // duration; Live's retained implementation lacks that final cleanup branch.
    public void Update(Action baseUpdate,Action<int,int> move)
    {
        baseUpdate();
        if(!Visible)return;
        if(TransitionTick<TransitionDuration)
        {
            TransitionTick=unchecked(TransitionTick+1);
            if(!Position.Empty){NativePoint point=Position.Tick(TransitionTick);X=point.X;Y=point.Y;move(X,Y);}
            if(!Alpha.Empty)Opacity=Alpha.Tick(TransitionTick);
        }
        else if(TransitionTick==TransitionDuration){TransitionDuration=0;Position.Clear();}
    }
}
