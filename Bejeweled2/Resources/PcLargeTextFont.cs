using Microsoft.Xna.Framework;

namespace Sexy;

// PC FONT_HUGE -> QuincyCaps74gold2 (resource extraction0x5d5369,
// global0x679d88). Keep original texels/offsets/kerning and scale submissions
// to the mobile40-unit baseline, without reducing the font's bitmap.
internal sealed class PcLargeTextFont : Font
{
    private const double Scale=40d/87d;
    private readonly ImageFont original;
    private readonly FontLayer layer;
    public PcLargeTextFont(SexyAppBase app):this(new ImageFont(app,"fonts/pc/QuincyCaps74gold2.dat")){}
    private PcLargeTextFont(ImageFont original)
    {
        this.original=original;
        if(!original.mFontData.mInitialized)throw new IOException("Missing PC FONT_HUGE.");
        layer=original.mFontData.mFontLayerList.Single();
        mAscent=40;mHeight=Scaled(original.GetHeight());mMaxCharHeight=mHeight;
    }
    private static int Scaled(double value)=>(int)Math.Round(value*Scale,MidpointRounding.AwayFromZero);
    public override int StringWidth(string text)=>Scaled(original.StringWidth(text));
    public override int CharWidth(char ch)=>Scaled(original.CharWidth(ch));
    public override int CharWidthKern(char ch,char previous)=>Scaled(original.CharWidthKern(ch,previous));
    public override Font Duplicate()=>new PcLargeTextFont(new ImageFont(original));
    public override void DrawString(Graphics g,int x,int y,string text,Color color,TRect clip)
    {
        int advance=0;g.PushState();g.SetColorizeImages(true);g.SetColor(color);
        try
        {
            for(int i=0;i<text.Length;i++)
            {
                if(!layer.GetCharData(text[i],out var glyph))continue;
                var r=glyph.mImageRect;
                if(r.mWidth>0&&r.mHeight>0)
                {
                    int left=x+Scaled(advance+glyph.mOffset.mX),top=y+Scaled(glyph.mOffset.mY-layer.mAscent);
                    int right=x+Scaled(advance+glyph.mOffset.mX+r.mWidth),bottom=y+Scaled(glyph.mOffset.mY-layer.mAscent+r.mHeight);
                    g.DrawImage(layer.mImage,new TRect(left,top,right-left,bottom-top),r);
                }
                advance+=glyph.mWidth;
                if(i+1<text.Length&&layer.LookupKerningInfo(text[i+1],text[i],out short kern))advance+=kern;
            }
        }
        finally{g.PopState();}
    }
    public override void Dispose()=>original.Dispose();
    internal void DisposeImage()=>layer.mImage.Dispose();
}
