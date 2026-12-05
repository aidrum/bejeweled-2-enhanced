namespace Sexy;

// Original SparklyLogo's own interpolators/lifetime. It deliberately lacks the
// InterfaceButton's final position-key cleanup; do not merge those updates.
public sealed class NativeSparklyLogo
{
    public int X,Y,Width=301,Height=71,ParentWidth,ParentHeight,Tick;
    public bool Visible=true;
    public int HighlightX,HighlightY;
    public double Phase,Rotation,SecondRotation; // +0x80,+0x88,+0x90
    public int TransitionDuration,TransitionTick; // +0x98,+0x9c
    public float Opacity; // +0x128, set by transitions before Draw.
    public NativeKeyInterpolator<NativePoint> Position {get;}=NativeKeyInterpolators.Point(); // +0xa0
    public NativeKeyInterpolator<float> Alpha {get;}=NativeKeyInterpolators.Float(); // +0xe4

    // Native 0x0005ab0c.
    public void SetLayout(int direction)
    {
        HighlightX=direction==1?129:110;HighlightY=direction==1?10:1;
    }

    // Native 0x0005af18. Unlike InterfaceButton::SlideIn this entry does not
    // change visibility. Both key tracks are reset in the native order.
    public void SlideIn(int direction,float startSeconds,float endSeconds)
    {
        NativePoint target=new(X,Y),outside=direction switch
        {
            0=>new(ParentWidth,Y),1=>new(unchecked(-Width),Y),
            2=>new(X,unchecked(-Height)),3=>new(X,ParentHeight),_=>target
        };
        int end=(int)(endSeconds*100f),start=(int)(startSeconds*100f);
        Alpha.Clear();Position.Clear();Position.SetKey(start,outside,false,true);Position.SetKey(end,target,true,true);
        TransitionDuration=end;TransitionTick=0;Opacity=1;
    }

    // Native 0x0005ae60, two-key fade from one to zero.
    public void FadeOut(float startSeconds,float endSeconds)
    {
        int end=(int)(endSeconds*100f),start=(int)(startSeconds*100f);
        Position.Clear();Alpha.Clear();Alpha.SetKey(start,1,false,true);Alpha.SetKey(end,0,false,true);
        Opacity=1;TransitionTick=0;TransitionDuration=end;
    }

    // Complete native 0x0005ad0c. Constants are the target's double literals,
    // including its retained test of Rotation when updating SecondRotation.
    public void Update(Action<int,int> move)
    {
        Tick=unchecked(Tick+1);
        Rotation+=.015;if(Rotation>6.28318)Rotation-=6.28318;
        Phase+=.006;if(Phase>1.0)Phase-=1.0;
        SecondRotation-=.004;
        if(Rotation<0)Rotation+=6.28318;
        if(!Visible || TransitionTick>=TransitionDuration)return;
        TransitionTick=unchecked(TransitionTick+1);
        if(!Position.Empty){NativePoint p=Position.Tick(TransitionTick);X=p.X;Y=p.Y;move(X,Y);}
        if(!Alpha.Empty)Opacity=Alpha.Tick(TransitionTick);
    }

    // Native Draw 0x0005ab34 after base Widget::Draw. The caller supplies the
    // widget's translation; native graphics resource globals are retained.
    public IReadOnlyList<NativeGemDraw> BuildDraws()
    {
        if(!(Opacity>0))return [];
        float alpha=Opacity*255f;int baseAlpha=Opacity<1f?(int)alpha:255;
        double pulse=Math.Abs((Phase+Phase)-1.0);
        return [new(0x2f5ea8,0,0,new(0,0,301,71),new(255,255,255,baseAlpha),false),
            new(0x2f62d4,HighlightX,HighlightY,default,new(255,255,255,(int)((double)alpha*pulse)),true,true,Rotation),
            new(0x2f62d4,HighlightX,HighlightY,default,new(255,255,255,(int)((double)alpha*(1.0-pulse))),true,true,SecondRotation)];
    }
}
