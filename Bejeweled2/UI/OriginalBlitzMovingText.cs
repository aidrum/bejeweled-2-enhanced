using Microsoft.Xna.Framework;

namespace Sexy;

internal sealed class OriginalBlitzMovingText : IDisposable
{
    private readonly NativeBlitzMovingText state=new();
    private MemoryImage? image;
    public void Show(string text,int duration)
    {
        image??=new MemoryImage();if(image.mWidth==0)image.Create(375,46);
        bool previous=Graphics.IsSpriteBatchBegun();var g=Graphics.GetNew(image);
        try{g.Clear(Color.Transparent);g.SetColor(Color.Yellow);g.SetFont(Res.FONT_BIG_TEXT);g.DrawString(text,4,40);}
        finally{g.EndOffscreen(previous);}
        state.Start(Res.FONT_BIG_TEXT.StringWidth(text),duration,40,80,66,30);
    }
    public void Update(CBoardBej3State board)=>state.Update(board.Int(0xa8),0);
    public void Draw(Graphics g,CBoardBej3State board)
    {
        if(image is null||state.Draw(board) is not {} draw)return;var d=draw.Destination;var s=draw.Source;
        g.PushState();g.SetDrawMode(0);g.SetColorizeImages(true);g.SetColor(new Color(255,255,255,draw.Alpha));
        g.DrawImage(image,new TRect(d.X,d.Y,d.Width,d.Height),new TRect(s.X,s.Y,s.Width,s.Height));g.PopState();
    }
    public void Dispose()=>image?.Dispose();
}
