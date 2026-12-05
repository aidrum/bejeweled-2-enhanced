using Microsoft.Xna.Framework;

namespace Sexy;

// Native ScoresWidget 0x000d3510. Drawing/input/layout/rank logic lives in Core.
public sealed class OriginalScoresWidget : OriginalInterfaceControl
{
    private readonly Bejeweled2App app;
    public NativeScoresWidget State {get;}
    public OriginalScoresWidget(Bejeweled2App app){this.app=app;State=new(app.Profile.LastHighScoreMode);}
    public void Setup()=>State.Setup(app.Profile);
    public void LayoutScores(int direction)=>State.Layout(mWidth,mHeight);
    public override void MouseUp(int x,int y,int clicks)=>State.TouchEnded(x,y,mWidth,()=>app.PlaySample(Res.SOUND_CLICK));
    public override void Draw(Graphics g)
    {
        var calls=new NativeScoresDrawCalls(g.SetColorizeImages,(r,b,c,a)=>g.SetColor(new Color(r,b,c,a)),
            r=>g.DrawImageBox(new TRect(r.X,r.Y,r.Width,r.Height),Res.IMAGE_ALERT_BG),
            button=>g.SetFont(button?Res.FONT_BUTTON:Res.FONT_TEXT),()=>g.GetFont().GetAscent(),()=>g.GetFont().GetHeight(),text=>g.GetFont().StringWidth(text),
            g.DrawString,r=>g.FillRect(r.X,r.Y,r.Width,r.Height),additive=>g.SetDrawMode(additive?1:0),
            (text,x,y,clip)=>{g.PushState();g.SetClipRect(clip.X,clip.Y,clip.Width,clip.Height);g.DrawString(text,x,y);g.PopState();},
            (text,y)=>g.DrawString(text,unchecked(mWidth-g.GetFont().StringWidth(text))/2,y));
        State.Draw(mWidth,mHeight,app.mWidth>app.mHeight,Motion.Opacity,app.Profile,calls);
    }
}
