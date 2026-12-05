using Microsoft.Xna.Framework;

namespace Sexy;

// Native0x1eda0's logical375x46 image/animation is retained. A2x cache
// preserves the imported PC font's detail through the spring animation.
public sealed class OriginalBoardAnnouncement(bool mobileFont=false) : IDisposable
{
    private readonly NativeBoardAnnouncement state=new();
    private MemoryImage? image;
    private Image? rendered;
    public void Show(BoardTextRequest request)
    {
        if(image is null){image=CreateImage();rendered=new Image(image,0,0,375,46){TexelScaleX=2,TexelScaleY=2};}
        Font font=mobileFont?Res.MobileFont("FONT_HUGE"):Res.FONT_HUGE;
        bool wasInFrame=Graphics.IsSpriteBatchBegun();Graphics g=Graphics.GetNew(image);
        var transform=new XnaTransform2D(Matrix.CreateScale(2));Graphics.PushTransform(ref transform,true);
        try{g.Clear(Color.Transparent);g.SetColor(Color.White);g.SetFont(font);g.DrawString(request.Text,8,40);}
        finally{Graphics.PopTransform();g.EndOffscreen(wasInFrame);}
        state.Start(font.StringWidth(request.Text),request.Duration);
    }
    private static MemoryImage CreateImage(){var result=new MemoryImage();result.Create(750,92);return result;}
    public void Reset()=>state.Active=false;
    public void Update(CBoardBej2State board)
    {state.Update(board.PauseCount,board.AppDialogCount);if(board.DoubleUpdateMode)state.Update(board.PauseCount,board.AppDialogCount);}
    public void Update(CBoardBej3State board,int dialogs)=>state.Update(board.Int(0xa8),dialogs); // Blitz+ac is false.
    public void Draw(Graphics g,CBoardBej3State board)=>Draw(g,state.Draw(board));
    public void Draw(Graphics g,CBoardBej2State board)
        =>Draw(g,state.Draw(board));
    private void Draw(Graphics g,NativeAnnouncementDraw? request)
    {
        if(rendered is null || request is not {} draw)return;
        var d=draw.Destination;var s=draw.Source;
        g.SetColorizeImages(true);g.SetColor(new Color(255,255,255,draw.Alpha));
        g.DrawImage(rendered,new TRect(d.X,d.Y,d.Width,d.Height),new TRect(s.X,s.Y,s.Width,s.Height));
        g.SetColorizeImages(false);
    }
    public void Dispose(){image?.Dispose();image=null;rendered=null;}
}
