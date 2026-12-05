using Microsoft.Xna.Framework;

namespace Sexy;

// Single-font paragraphs of FancyTextWidget 0x00044a98 / 0x00043d4c /
// 0x000434e0 / 0x00043700. Rich text remains a separate composer path.
public sealed class OriginalPlainTextWidget(Font font) : OriginalInterfaceControl
{
    private readonly List<NativeTextLine> lines=[];
    public void Compose(IReadOnlyList<string> paragraphs)
    {
        lines.Clear();int top=0;
        foreach(string paragraph in paragraphs)
        {
            var composed=NativePlainText.Compose(paragraph,mWidth,font.StringWidth,font.CharWidthKern,font.GetAscent(),font.GetLineSpacing());
            foreach(var line in composed.Lines)lines.Add(line with{Baseline=unchecked(line.Baseline+top)});
            top=unchecked(top+composed.Height);
        }
        Resize(mX,mY,mWidth,top);
    }
    public override void Draw(Graphics g)
    {
        g.SetFont(font);g.SetColorizeImages(true);g.SetColor(new Color(255,255,255,(int)(Motion.Opacity*255f)));
        foreach(var line in lines)g.DrawString(line.Text,line.X,line.Baseline);
    }
}
