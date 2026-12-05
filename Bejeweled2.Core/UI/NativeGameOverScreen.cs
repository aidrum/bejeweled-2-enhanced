using System.Globalization;

namespace Sexy;

public enum NativeGameOverPart{Heading,Background,Play,Menu,Scores}
public sealed record NativeGameOverLayoutCalls(Action<bool> SetVisible,Action<int,int> Resize,
    Func<int,NativeUiWidget> Label,Func<NativeGameOverPart,NativeUiWidget> Widget,Action<int,string> SetValue);
public sealed record NativeGameOverTransitionCalls(Action<int,int,float,float> SlideLabel,
    Action<int,float,float> FadeLabel,Action<NativeGameOverPart,int,float,float> SlideControl,
    Action<NativeGameOverPart,bool,float,float> FadeControl,Action<NativeGameOverPart,int,float,float> SlideButton,
    Action<NativeGameOverPart,float,float> FadeButton,Action<float> SetDuration);

public static class NativeGameOverScreen
{
    // Original UTF-32 strings initialized by 0x000085a4, not Live's later UI.
    public static readonly string[] StatNames=["Game Duration","Gems Collected","Biggest Cascade","Biggest Combo","Total Score"];

    // Complete layout 0x0005ce18. Original insets from 0x000085a4 are
    // (10,9,10,10), (16,15,16,16), (28,21,28,22), respectively.
    public static void Layout(int width,int height,int labelWidth,int sessionSeconds,int gems,
        int biggestCascade,int biggestCombo,int score,NativeGameOverLayoutCalls c)
    {
        c.SetVisible(true);c.Resize(width,height);
        int minutes=sessionSeconds/60,seconds=unchecked(sessionSeconds-minutes*60);
        c.SetValue(5,minutes.ToString(CultureInfo.InvariantCulture).PadLeft(2,' ')+":"+seconds.ToString(CultureInfo.InvariantCulture).PadLeft(2,'0'));
        int[] values=[gems,biggestCascade,biggestCombo,score];
        for(int i=0;i<values.Length;i++)c.SetValue(6+i,values[i].ToString("N0",CultureInfo.InvariantCulture));
        var heading=c.Widget(NativeGameOverPart.Heading);var h=heading.Rect;heading.Move(unchecked(width-h.Width)/2,0);h=heading.Rect;
        int boxY=unchecked((15-9)/2-15+(h.Y*2+h.Height)/2);
        var rows=new NativeSourceRect(28,unchecked(h.Height+h.Y),unchecked(width-28-28),0);
        for(int i=0;i<5;i++)NativeUiLayout.Row(c.Label(i),labelWidth,c.Label(5+i),ref rows);
        c.Widget(NativeGameOverPart.Background).Resize(new(0,boxY,width,unchecked(22+rows.Y-boxY)));
        var bottom=new NativeSourceRect(0,height,width,0);
        NativeUiLayout.PairAbove(c.Widget(NativeGameOverPart.Menu),c.Widget(NativeGameOverPart.Scores),ref bottom);
        NativeUiLayout.Above(c.Widget(NativeGameOverPart.Play),ref bottom);
    }

    // Complete entrance 0x0005cc30; native float32 row offsets are retained.
    public static void Enter(NativeGameOverTransitionCalls c)
    {
        for(int i=0;i<5;i++){float start=(float)i*.1f,end=start+.3f;c.SlideLabel(i,1,start,end);c.SlideLabel(5+i,0,start,end);}
        c.FadeControl(NativeGameOverPart.Background,true,0,.5f);c.SlideControl(NativeGameOverPart.Heading,2,0,.3f);
        c.SlideButton(NativeGameOverPart.Play,3,0,.4f);c.SlideButton(NativeGameOverPart.Menu,1,.1f,.5f);
        c.SlideButton(NativeGameOverPart.Scores,0,.1f,.5f);c.SetDuration(.8f);
    }
    // Complete exit 0x0005cd60.
    public static void Exit(NativeGameOverTransitionCalls c)
    {
        for(int i=0;i<10;i++)c.FadeLabel(i,0,.5f);
        c.FadeControl(NativeGameOverPart.Background,false,0,.5f);c.FadeControl(NativeGameOverPart.Heading,false,0,.5f);
        c.FadeButton(NativeGameOverPart.Play,0,.5f);c.FadeButton(NativeGameOverPart.Menu,0,.5f);
        c.FadeButton(NativeGameOverPart.Scores,0,.5f);c.SetDuration(.5f);
    }
}
