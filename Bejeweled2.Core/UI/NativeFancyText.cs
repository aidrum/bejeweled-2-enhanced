using System.Text;

namespace Sexy;

public sealed record NativeFancyFont(int Id,int Ascent,int Height,int LineSpacing,
    Func<string,int> Measure,Func<int,int,int> Kern);
public sealed record NativeFancyImage(uint Key,int Width,int Height,bool Animated=false);
public sealed class NativeFancyChunk(string text,NativeFancyFont? font,NativeColor color,int width)
{
    public readonly string Text=text;
    public readonly NativeFancyFont? Font=font;
    public readonly NativeColor Color=color;
    public int X,Y,Width=width,Height=font?.Height??0;
    public NativeFancyImage? Image;
    public NativePoint TextOffset=new(0,font?.Ascent??0); // Chunk+2c/+30.
}
public readonly record struct NativeFancyDraw(int Font,string Text,int X,int Y,NativeColor Color,uint Image=0,int Frame=-1);

// FancyTextWidget text and image composition. Target wchar_t is UTF-32;
// image/font allocation and physical graphics remain platform services.
public sealed class NativeFancyText
{
    public readonly List<NativeFancyChunk> Chunks=[];
    public int Width,Height;
    public int Alignment=-1,ActiveColumn,ColumnCount=1,TopOfSection,BottomOfSection,TopOfLine,TextBaseline,LineWidth,FirstChunkOnLine;
    public NativeFancyFont? Font;
    public int ImageFrame; // +150, used only by animated image Draw.
    public NativeColor Color=new(0,0,0,255);
    // 0x438ac. Geometry survives Clear, composition state does not.
    public void Clear()
    {
        Chunks.Clear();Alignment=-1;Color=new(0,0,0,255);Font=null;ActiveColumn=0;ColumnCount=1;
        TopOfSection=0;BottomOfSection=0;TopOfLine=0;TextBaseline=0;LineWidth=0;FirstChunkOnLine=0;
    }
    // 0x439bc. Native uses top + ascent here; Live's minus is inapplicable.
    public int AddText(string text)
    {
        var font=Font??throw new InvalidOperationException("Native composition requires a font.");
        int first=Chunks.Count,width=font.Measure(text);Chunks.Add(new(text,font,Color,width));
        LineWidth=unchecked(LineWidth+width);TextBaseline=Math.Max(TextBaseline,unchecked(TopOfLine+font.Ascent));return first;
    }
    // Complete image-with-caption chunk0x44544. Image geometry, rather than
    // font metrics, establishes the line baseline; the optional caption uses
    // the current font's ascent plus the supplied text offset.
    public int AddImage(NativeFancyImage image,string text,NativePoint offset)
    {
        int first=Chunks.Count;
        Chunks.Add(new(text,Font,Color,image.Width){Image=image,Height=image.Height,
            TextOffset=new(offset.X,unchecked(offset.Y+(Font?.Ascent??0)))});
        LineWidth=unchecked(LineWidth+image.Width);TextBaseline=Math.Max(TextBaseline,unchecked(TopOfLine+image.Height));return first;
    }
    // Complete AddSpace0x436b8; independent of the current font/line baseline.
    public void AddVerticalSpace(int amount)
    {TopOfLine=unchecked(TopOfLine+amount);BottomOfSection=Math.Max(BottomOfSection,TopOfLine);}
    // Complete0x434e0, including original image height (Live's 1.3 is absent).
    public void NewLine(int extra)
    {
        int columnWidth=Width/ColumnCount,x=unchecked(ActiveColumn*columnWidth);
        if(Alignment==0)x=unchecked(x+unchecked(columnWidth-LineWidth)/2);
        else if(Alignment>0)x=unchecked(x+unchecked(columnWidth-LineWidth));
        int spacing=0;
        for(int i=FirstChunkOnLine;i<Chunks.Count;i++)
        {
            var chunk=Chunks[i];chunk.X=x;chunk.Y=unchecked(TextBaseline-(chunk.Image is null?chunk.Font!.Ascent:chunk.Height));
            x=unchecked(x+chunk.Width);spacing=Math.Max(spacing,chunk.Image is null?chunk.Font!.LineSpacing:chunk.Height);
        }
        if(spacing==0)spacing=(Font??throw new InvalidOperationException("Native composition requires a font.")).LineSpacing;
        FirstChunkOnLine=Chunks.Count;TopOfLine=unchecked(TopOfLine+spacing+extra);
        BottomOfSection=Math.Max(BottomOfSection,TopOfLine);LineWidth=0;
    }
    // Complete 0x43d4c. Preserve native caret skipping, newline accounting,
    // carried kerning/width and the original (count + 1) returned upper bound.
    public (int First,int End) AddWrappedText(string text,int extraLineSpacing=0)
    {
        int[] units=text.EnumerateRunes().Select(r=>r.Value).ToArray();
        int first=Chunks.Count,start=0,lastBreak=0,accumulated=0,widthAtBreak=0,previous=0;
        int columnWidth=Width/ColumnCount;
        for(int i=0;i<units.Length;)
        {
            int c=units[i++];
            if(c=='^')
            {
                if(i<units.Length && units[i]=='^')i++;
                else continue;
            }
            else if(c=='\n')
            {
                if(start<i)
                {if(i-start>1)AddText(Part(start,i-1));NewLine(extraLineSpacing);}
                start=i;lastBreak=i;accumulated=0;
            }
            else if(IsSpace(c)){lastBreak=i;widthAtBreak=accumulated;}
            accumulated=unchecked(accumulated+Font!.Kern(c,previous));
            if(unchecked(accumulated+LineWidth)>columnWidth && start<lastBreak)
            {
                int left=start,right=lastBreak;
                while(left<right && IsSpace(units[left]))left++;
                while(left<right && IsSpace(units[right-1]))right--;
                AddText(Part(left,right));NewLine(extraLineSpacing);
                accumulated=unchecked(accumulated-widthAtBreak);start=lastBreak;
            }
            previous=c;
        }
        AddText(Part(start,units.Length));return (first,unchecked(Chunks.Count+1));
        string Part(int from,int to){var b=new StringBuilder();for(int i=from;i<to;i++)b.Append(char.ConvertFromUtf32(units[i]));return b.ToString();}
    }
    private static bool IsSpace(int c)=>c<128?c is ' ' or '\t' or '\n' or '\r' or '\v' or '\f':Rune.IsWhiteSpace(new Rune(c));
    // 0x43700. Option1 checks fit; it does not vertically center like Live.
    public bool ComposeFinish(int option)
    {
        if(option==0){Height=BottomOfSection;return true;}
        if(option==2){int offset=unchecked(Height-BottomOfSection)/2;foreach(var chunk in Chunks)chunk.Y=unchecked(chunk.Y+offset);}
        return BottomOfSection<=Height;
    }
    // Draw0x437a8 emits an image before its optional caption. The saved text
    // offset includes ascent; alpha always multiplies in float precision.
    public IReadOnlyList<NativeFancyDraw> BuildDraws(float opacity)
    {
        var draws=new List<NativeFancyDraw>();
        foreach(var chunk in Chunks)
        {
            var color=new NativeColor(chunk.Color.R,chunk.Color.G,chunk.Color.B,(int)((float)chunk.Color.A*opacity));
            if(chunk.Image is {} image)draws.Add(new(-1,"",chunk.X,chunk.Y,color,image.Key,image.Animated?ImageFrame:-1));
            if(chunk.Font is {} font)draws.Add(new(font.Id,chunk.Text,unchecked(chunk.X+chunk.TextOffset.X),unchecked(chunk.Y+chunk.TextOffset.Y),color));
        }
        return draws;
    }
}
