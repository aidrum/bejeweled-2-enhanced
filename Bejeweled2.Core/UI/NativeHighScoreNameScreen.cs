namespace Sexy;

public sealed record NativeHighScoreNameLayoutCalls(Action<bool> SetVisible,Action<int,int> Resize,
    NativeUiWidget Heading,NativeUiWidget Ring,NativeUiWidget Edit,Action ComposeHeading);
public sealed record NativeHighScoreNameTransitionCalls(Action<int,int,float,float> Slide,
    Action<int,float,float> Fade,Action<bool> SetEditVisible,Action<int,float,bool,bool> SetFaderKey,
    Action<float> SetDuration,Action<bool> SetEditMoving);

public static class NativeHighScoreNameScreen
{
    // Original UTF-32 literals 0x002adc60/0x002adca4/0x002add18.
    public static readonly string[] HeadingLines=["Congratulations!","You earned a new high score!","ENTER YOUR NAME"];
    // Complete 0x000d204c; font composition is a separate service.
    public static void Layout(int width,int height,NativeHighScoreNameLayoutCalls c)
    {
        c.SetVisible(true);c.Resize(width,height);c.Heading.Resize(new(10,10,unchecked(width-20),0));
        c.ComposeHeading();var heading=c.Heading.Rect;var ring=c.Ring.Rect;
        c.Ring.Resize(new(heading.X,unchecked(heading.Y+heading.Height),heading.Width,ring.Height));
        ring=c.Ring.Rect;c.Edit.Resize(new(ring.Height,unchecked(ring.Height-30)/2,unchecked(ring.Width-ring.Height*2),30));
    }
    // Complete 0x000d1f98 and 0x000d1eec. SetKey retains existing keys.
    public static void Enter(NativeHighScoreNameTransitionCalls c)
    {
        c.Slide(0,2,0,.5f);c.Slide(1,2,0,.5f);c.SetEditVisible(true);
        c.SetFaderKey(0,0,false,true);c.SetFaderKey(60,1,false,true);c.SetDuration(.5f);c.SetEditMoving(true);
    }
    public static void Exit(NativeHighScoreNameTransitionCalls c)
    {
        c.Fade(0,0,.5f);c.Fade(1,0,.5f);c.SetEditVisible(false);
        c.SetFaderKey(0,1,false,true);c.SetFaderKey(50,0,false,true);c.SetDuration(.5f);c.SetEditMoving(true);
    }
    // 0x000d1d78, after the base interface Update; strict signed comparison.
    public static void Update(int tick,int transitionEnd,Action<bool> setEditMoving)
    {if(transitionEnd<tick)setEditMoving(false);}
    // 0x000d1eb8, after base completion.
    public static void Complete(uint role,Action focusEdit){if(role==1)focusEdit();}
    // 0x000d1e00. The existing native-compared key interpolator supplies fader.
    public static int DimAlpha(bool empty,float fader)=>empty?167:(int)(fader*167f);
    // Complete edit listener 0x000d1dac; an empty return preserves the score name.
    public static void Submit(string name,Action<string> updateScoreName,Action<int> setUiState)
    {if(name.Length!=0)updateScoreName(name);setUiState(22);}
}
