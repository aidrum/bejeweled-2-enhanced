namespace Sexy;

public sealed record NativeHelpLayoutCalls(Action<bool> Visible,Action<int,int> Resize,NativeUiWidget Title,NativeUiWidget Back,
    Func<int> FontHeight,Action ClearTitle,Action TitleFont,Action<int> AlignTitle,Action WhiteTitle,
    Action<string,int> ComposeTitle,Action<int> NewLine,Action<int> JustifyTitle,
    Action<bool> ButtonImages,Action<string> ButtonLabel,Action Grid);
public sealed record NativeHelpTransitionCalls(Action<int,int,float,float> Slide,Action<int,float,float> Fade,
    Action ClearFader,Action<int,float,bool,bool> FaderKey,Action<float> Duration,Action<int> Animate,Action ApplyChannels,Action ClearTimeline);
public sealed record NativeHelpUpdateCalls(Action TitleUpdate,Func<float,float> FaderTick,Action TimelineInt,
    Action<float> TimelineFloat,Func<bool> AtEnd,Action<int> Animate,Action Dirty);

public sealed class NativeHelpScreen
{
    public readonly List<int> Rotation=[]; // +0x128 vector
    public int PanelIndex; // +0x134
    public float Alpha; // +0xe4
    public double StarFade,StarRotation,StarRotation2; // +0x194/+0x19c/+0x1a4
    public NativeKeyInterpolator<float> Fader {get;}=NativeKeyInterpolators.Float(); // +0xa0

    // Complete SetupForState 0x0002d1f4, text/child/image services adapted.
    public void Layout(int state,int width,int height,NativeHelpLayoutCalls c)
    {
        c.Visible(true);c.Resize(width,height);int line=c.FontHeight();
        c.Title.Resize(new(0,0,width,unchecked(line*(state is 11 or 30 or 34?2:1))));
        c.ClearTitle();c.TitleFont();c.AlignTitle(0);c.WhiteTitle();
        string title=state==8?"WELCOME TO BLITZ":state==9?"HOW TO USE\nBOOSTS AND COINS":state==10?"NEW TO BLITZ":state is 11 or 30 or 34?"HOW TO PLAY\nBEJEWELED BLITZ":"HOW TO PLAY";
        c.ComposeTitle(title,0);c.NewLine(0);c.JustifyTitle(1);
        c.ButtonImages(unchecked((uint)(state-6))<2);c.ButtonLabel(unchecked((uint)(state-8))<3?"CONTINUE":"BACK");
        int backHeight=c.Back.Rect.Height;c.Back.Resize(new(0,unchecked(height-backHeight),width,backHeight));
        if(unchecked((uint)PanelIndex)<unchecked((uint)Rotation.Count))c.Grid();
    }
    // Complete entrance 0x0002c800. The target's rotation differs from Live.
    public void Enter(int state,NativeHelpTransitionCalls c)
    {
        c.Slide(0,2,0,.5f);c.Slide(1,3,0,.5f);c.ClearFader();
        c.FaderKey(0,0,false,true);c.FaderKey(50,1,false,true);c.Duration(.5f);
        Rotation.Clear();Rotation.AddRange(state switch
        {
            8=>[5,4,7,8,12,11,10,6,9],9=>[7,8,12,11,10],10=>[12,11,10],
            11 or 30 or 34=>[4,1,2,9,3,6,7,8,11,10],_=>[0,1,2,3]
        });
        c.Animate(0);c.ApplyChannels();
    }
    // Complete exit 0x0002653c; C++ timeline/container cleanup is a service.
    public void Exit(NativeHelpTransitionCalls c)
    {
        c.Fade(0,0,.5f);c.Fade(1,0,.5f);c.ClearFader();
        c.FaderKey(0,1,false,true);c.FaderKey(50,0,false,true);c.Duration(.5f);c.ClearTimeline();
    }
    // Complete ButtonDepress 0x00025fec, including tutorial register values
    // that the decompiler omits at state8's first 0x32928 call (r1 is still8).
    public static void Button(int id,int state,Action<int> seen,Action blitz,Action<int> setState)
    {
        if(id!=0)return;
        if(state==8){seen(8);seen(10);seen(11);blitz();}
        else if(state==9){seen(10);seen(11);blitz();}
        else if(state==10){seen(11);blitz();}
        else if(state is 7 or 11 or 30 or 34){seen(3);setState(state==7?4:state==11?5:state==30?29:33);}
        else setState(3);
    }
    // Complete Update 0x0002c6ac after shared InterfaceWidget::Update. Preserve
    // the native one-step phase corrections and exact decimal double constants.
    public void Update(int tick,int start,int end,bool titlePresent,NativeHelpUpdateCalls c)
    {
        StarRotation+=.015;if(StarRotation>6.28318)StarRotation-=6.28318;
        StarFade+=.006;if(StarFade>1)StarFade-=1;
        StarRotation2-=.004;if(StarRotation<0)StarRotation+=6.28318;
        if(titlePresent)c.TitleUpdate();
        if(tick>end)
        {
            c.TimelineInt();c.TimelineFloat(1);
            if(c.AtEnd())c.Animate(unchecked((int)(unchecked((uint)(PanelIndex+1))%unchecked((uint)Rotation.Count))));
        }
        else Alpha=c.FaderTick((float)unchecked(tick-start));
        c.Dirty();
    }
}
