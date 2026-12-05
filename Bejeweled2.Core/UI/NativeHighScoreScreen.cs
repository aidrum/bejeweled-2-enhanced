namespace Sexy;

public sealed record NativeHighScoreLayoutCalls(Action<bool> SetVisible,Action<int,int> Resize,
    NativeUiWidget Back,NativeUiWidget Reset,NativeUiWidget Scores,Action SetupScores,Action<int> LayoutScores);
public sealed record NativeHighScoreTransitionCalls(Action<int,int,float,float> SlideButton,Action<int,float,float> FadeButton,
    Action<int,float,float> SlideScores,Action<float,float> FadeScores,Action<float> Duration);
public static class NativeHighScoreScreen
{
    // Complete 0x0005e344; original PairAbove helper.
    public static void Layout(int width,int height,int direction,NativeHighScoreLayoutCalls c)
    {
        c.SetVisible(true);c.Resize(width,height);var frame=new NativeSourceRect(0,height,width,0);
        NativeUiLayout.PairAbove(c.Back,c.Reset,ref frame);c.SetupScores();
        c.Scores.Resize(frame with{Y=0,Height=frame.Y});c.LayoutScores(direction);
    }
    public static void Enter(NativeHighScoreTransitionCalls c) // 0x0005e2e4
    {c.SlideButton(0,1,0,.5f);c.SlideButton(1,0,0,.5f);c.SlideScores(2,.05f,.5f);c.Duration(.5f);}
    public static void Exit(NativeHighScoreTransitionCalls c) // 0x0005e294
    {c.FadeButton(0,0,.5f);c.FadeButton(1,0,.5f);c.FadeScores(0,.5f);c.Duration(.5f);}
    // Complete 0x0005e1fc, including separate Blitz options states.
    public static void Button(int id,int state,Action reset,Action<int> setState)
    {if(id==1)reset();else if(id==0)setState(state==14?22:state==13?4:state==31?29:state==35?33:3);}
}
