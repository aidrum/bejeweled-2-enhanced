namespace Sexy;

public readonly record struct NativeAlertButtonSize(float WidthFactor,int Height);
public sealed record NativeAlertLayoutResult(NativeSourceRect Box,NativeSourceRect TextFrame,
    NativeFancyText Text,IReadOnlyList<NativeSourceRect> Buttons);

public static class NativeAlertLayout
{
    // Complete Alert::Layout 0x50f6c. Insets come from actual static initializer
    // 0x7854 -> 0xc578 at 0x33b8d0: left20, top18, right20, bottom26.
    public static NativeAlertLayoutResult Layout(int width,int height,string heading,string body,
        NativeFancyFont headingFont,NativeFancyFont bodyFont,IReadOnlyList<NativeAlertButtonSize> buttons)
    {
        var text=new NativeFancyText{Width=260,Height=0};text.Clear();text.Alignment=0;
        text.Font=headingFont;text.Color=new(255,255,255);text.AddWrappedText(heading);text.NewLine(4);
        text.Font=bodyFont;text.Color=new(255,255,255);text.AddWrappedText(body);text.NewLine(4);text.ComposeFinish(0);
        int x=20,y=unchecked(text.Height+18);var rects=new List<NativeSourceRect>(buttons.Count);
        foreach(var button in buttons)
        {
            int buttonWidth=(int)((float)260*button.WidthFactor);rects.Add(new(x,y,buttonWidth,button.Height));
            x=unchecked(x+buttonWidth);
            if(x>=280){x=20;y=unchecked(y+button.Height);}
        }
        int boxHeight=unchecked(y+26),boxX=unchecked(width-300)/2,boxY=unchecked(height-boxHeight)/2;
        for(int i=0;i<rects.Count;i++){var r=rects[i];rects[i]=new(unchecked(r.X+boxX),unchecked(r.Y+boxY),r.Width,r.Height);}
        return new(new(boxX,boxY,300,boxHeight),new(unchecked(20+boxX),unchecked(18+boxY),260,text.Height),text,rects);
    }
}
