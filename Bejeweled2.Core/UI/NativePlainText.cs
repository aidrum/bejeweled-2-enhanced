namespace Sexy;

public readonly record struct NativeTextLine(string Text,int X,int Baseline);

// Single-font host adapter over the native-validated FancyText composer.
// Action-sheet messages use the existing UTF-16 bitmap-font service interface.
public static class NativePlainText
{
    // 0x00043d4c with AddText 0x000439bc and NewLine 0x000434e0.
    public static (IReadOnlyList<NativeTextLine> Lines,int Height) Compose(string text,int width,
        Func<string,int> measure,Func<char,char,int> kern,int ascent,int lineSpacing,int justification=0)
    {
        var composed=new NativeFancyText{Width=width,Alignment=justification,
            Font=new(0,ascent,0,lineSpacing,measure,(c,p)=>kern(unchecked((char)c),unchecked((char)p)))};
        composed.AddWrappedText(text);composed.NewLine(0);composed.ComposeFinish(0);
        return (composed.Chunks.Select(c=>new NativeTextLine(c.Text,c.X,unchecked(c.Y+ascent))).ToArray(),composed.Height);
    }
}
