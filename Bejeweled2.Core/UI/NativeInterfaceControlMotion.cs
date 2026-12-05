namespace Sexy;

// InterfaceControl has a distinct base layout/update from InterfaceButton.
// Native control position keys survive the end of the transition; importing
// the button's final cleanup would change these labels/sliders/checkboxes.
public sealed class NativeInterfaceControlMotion
{
    public int X,Y,Width,Height,ParentWidth,ParentHeight;
    public bool Visible=true;
    public int TransitionDuration,TransitionTick; // +0x78/+0x7c
    public float Opacity=1; // +0x108
    public NativeKeyInterpolator<NativePoint> Position {get;}=NativeKeyInterpolators.Point(); // +0x80
    public NativeKeyInterpolator<float> Alpha {get;}=NativeKeyInterpolators.Float(); // +0xc4
    public bool Busy=>!Position.Empty;
    // Complete 0x0005c3e0.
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
    // Complete 0x0005c314 / 0x0005c25c.
    public void FadeIn(float start,float end)=>Fade(true,start,end);
    public void FadeOut(float start,float end)=>Fade(false,start,end);
    private void Fade(bool enter,float startSeconds,float endSeconds)
    {
        int end=(int)(endSeconds*100f),start=(int)(startSeconds*100f);
        Position.Clear();Alpha.Clear();Alpha.SetKey(start,enter?0f:1f,false,true);Alpha.SetKey(end,enter?1f:0f,false,true);
        Opacity=enter?0f:1f;TransitionTick=0;TransitionDuration=end;if(enter)Visible=true;
    }
    // Complete 0x0005c1a0; do not add InterfaceButton's cleanup branch.
    public void Update(Action baseUpdate,Action<int,int> move)
    {
        baseUpdate();if(!Visible || TransitionTick>=TransitionDuration)return;
        TransitionTick=unchecked(TransitionTick+1);
        if(!Position.Empty){NativePoint point=Position.Tick(TransitionTick);X=point.X;Y=point.Y;move(X,Y);}
        if(!Alpha.Empty)Opacity=Alpha.Tick(TransitionTick);
    }
}
