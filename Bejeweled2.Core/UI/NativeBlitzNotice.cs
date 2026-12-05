using System.Globalization;

namespace Sexy;

public sealed record NativeBlitzNoticeLayout(NativeFancyText Text,NativeSourceRect TextFrame,NativeSourceRect Background,NativeSourceRect Button);
public sealed record NativeBlitzNoticeTransitions(Action<int,float,float> SlideButton,Action<float,float> FadeButton,
    Action<float,float> EnterBackground,Action<float,float> ExitBackground,Action<float,float> EnterText,Action<float,float> ExitText,Action<float> Duration);

// Original text notice0xf1594 / NoticeScreen base0xed614. Header/body fields
// below are the native UTF32 literals, including the original Coin Bonus.
public static class NativeBlitzNotice
{
    public static (string Header,string Body) LimitContent(int state,int limit)
    {
        string count=limit<0?"":limit.ToString("N0",CultureInfo.InvariantCulture); //0x10d4c4, separator0x2e58e8=','.
        return state switch
        {
            25=>("Notice",$"You've earned the maximum of {count} Coins while offline.  Sign in to Facebook to enable Boosts and continue earning Coins!"), //2b0428/2b0604.
            37=>("Notice",$"You've earned the maximum of {count} experience points while offline.  Sign in to Facebook to continue earning XP!"), //2b0620.
            _=>throw new ArgumentOutOfRangeException(nameof(state))
        };
    }
    // Text branches0xf1860 -> heading/body helper0xf1504 -> base frame0xed7c4.
    public static NativeBlitzNoticeLayout Layout(int width,int height,int buttonHeight,NativePoint backgroundSize,
        string header,string body,NativeFancyFont headingFont,NativeFancyFont bodyFont)
    {
        var text=Compose(width,height,header,body,headingFont,bodyFont);
        return Finish(text,width,height,buttonHeight,backgroundSize);
    }
    // State17 branch0xf1c24..0xf1dc0: tiny-font measurement centers the
    // grouped amount on IMAGE_COIN_CATCHER with original text offset(+3,+5).
    public static NativeBlitzNoticeLayout LayoutCoinAward(int width,int height,int buttonHeight,NativePoint backgroundSize,
        int coins,string message,NativeFancyImage image,NativeFancyFont headingFont,NativeFancyFont bodyFont)
    {
        var text=Compose(width,height,"Coin Bonus",message,headingFont,bodyFont);
        string amount=coins<0?"":coins.ToString("N0",CultureInfo.InvariantCulture);
        int x=unchecked((image.Width-bodyFont.Measure(amount))/2+3);
        text.AddImage(image,amount,new(x,5));text.NewLine(6);
        return Finish(text,width,height,buttonHeight,backgroundSize);
    }
    private static NativeFancyText Compose(int width,int height,string header,string body,NativeFancyFont headingFont,NativeFancyFont bodyFont)
    {
        var text=new NativeFancyText{Width=width,Height=height};text.Clear();text.Alignment=0;text.Color=new(255,255,255,255);text.AddVerticalSpace(6);
        text.Font=headingFont;text.AddWrappedText(header,0);text.NewLine(6);
        text.Font=bodyFont;text.AddWrappedText(body,0);text.NewLine(6);return text;
    }
    private static NativeBlitzNoticeLayout Finish(NativeFancyText text,int width,int height,int buttonHeight,NativePoint backgroundSize)
    {
        text.ComposeFinish(0);
        int bottom=unchecked(height-buttonHeight),y=unchecked(bottom-text.Height)/2;
        var textFrame=new NativeSourceRect(unchecked(width-text.Width)/2,y,text.Width,text.Height);
        // Original Insets(28,21,28,22), initializer0xab84 -> BSS0x33de40.
        int requestedWidth=unchecked(width+56),requestedHeight=unchecked(text.Height+43);
        int boxWidth=Math.Max(backgroundSize.X,requestedWidth),boxHeight=Math.Max(backgroundSize.Y,requestedHeight);
        var box=new NativeSourceRect(unchecked(-28+(requestedWidth-boxWidth)/2),unchecked(y-21+(requestedHeight-boxHeight)/2),boxWidth,boxHeight);
        return new(text,textFrame,box,new(0,bottom,width,buttonHeight));
    }
    // Complete0xf14a0 ->0xed5d8. The text fade is the original .9f word at
    // ed610, so the enclosing transition lasts .9 although the button ends .5.
    public static void Enter(NativeBlitzNoticeTransitions c)
    {c.SlideButton(3,0,.5f);c.EnterBackground(0,.5f);c.EnterText(0,.9f);c.Duration(.9f);}
    public static void Exit(NativeBlitzNoticeTransitions c)
    {c.FadeButton(0,.5f);c.ExitBackground(0,.5f);c.ExitText(0,.5f);c.Duration(.5f);}
    // Original ButtonDepress0xf13d8; limit screens route through0x36690 again
    // so further pending notices retain their native acknowledgement order.
    public static void Button(int id,int state,Action completeRound,Action acknowledgeCoinAward,Action openBlitz)
    {if(id!=1002)return;if(state is 25 or 37)completeRound();else{if(state==17)acknowledgeCoinAward();openBlitz();}}
}
