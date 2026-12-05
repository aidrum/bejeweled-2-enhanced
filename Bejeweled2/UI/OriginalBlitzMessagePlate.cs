using Microsoft.Xna.Framework;

namespace Sexy;

// MessagePlateWidget0xce4dc: MonoGame render targets replace MemoryImages;
// original composition, snapshot ordering, channels and Draw live in the core.
public sealed class OriginalBlitzMessagePlate : OriginalInterfaceControl
{
    public NativeBlitzMessagePlate Model {get;}=new();
    private readonly OriginalFancyTextWidget text;
    private readonly OriginalPodIconButton medal;
    private MemoryImage? previous,current;
    private bool suppressBackground;
    private readonly uint background;
    public OriginalBlitzMessagePlate(uint background=0x2f6038)
    {
        this.background=background;var image=Res.NativeImages[background];Resize(0,0,image.mWidth,image.mHeight);
        text=new(Res.FONT_TINY_TEXT,Res.FONT_SCORE,Res.FONT_LEADERBOARD){mMouseVisible=false};AddWidget(text);
        // Native PodIconButton0x58f20, complete50px medal plus pause ring.
        medal=new(-1,null!,Res.IMAGE_LEADERBOARD_MEDAL_0){mMouseVisible=false};medal.SetVisible(false);AddWidget(medal);
    }
    public void ResetMessage()=>Model.Reset();
    public void SetTip(bool alert,string message)
        =>SetTip(alert?0x2f6098u:0x2f6090u,message);
    public void SetTip(uint iconKey,string message)
    {
        var icon=Res.NativeImages[iconKey];
        Model.SetTip(iconKey,message,mWidth,mHeight,new(icon.mWidth,icon.mHeight),
            OriginalFancyTextWidget.Metrics(0,Res.FONT_TINY_TEXT),()=>{(previous,current)=(current,previous);},Snapshot,ChildrenVisible);
    }
    public void SetRoundSummary(int score,int coins,bool newHigh,Image? medalImage)
    {
        if(medalImage is not null)medal.SetImages(medalImage,Res.IMAGE_PAUSE_BUTTON_RING,0);
        Model.RoundCoins=coins;
        var heading=newHigh?Res.IMAGE_LEADERBOARD_NEW_HIGH_SCORE:Res.IMAGE_LEADERBOARD_YOUR_SCORE;
        Model.SetRoundSummary(score,newHigh,mWidth,mHeight,medalImage is null?null:new(medal.mWidth,medal.mHeight),heading.mHeight,
            OriginalFancyTextWidget.Metrics(1,Res.FONT_SCORE),OriginalFancyTextWidget.Metrics(2,Res.FONT_LEADERBOARD),
            ()=>{(previous,current)=(current,previous);},Snapshot,ChildrenVisible);
        MarkDirty();
    }
    public void ClearMessage()=>Model.Clear(mHeight,()=>{(previous,current)=(current,previous);},Snapshot,ChildrenVisible);
    private void ChildrenVisible(bool value){text.SetVisible(value);medal.SetVisible(value&&Model.MedalVisible);}
    private void Snapshot()
    {
        text.Composition=Model.Text;var r=Model.TextFrame;text.Resize(r.X,r.Y,r.Width,r.Height);
        // A new tip can replace one whose snapshot animation still hides
        // the live text child. Capture the newly composed text, then let
        // BeginSnapshot apply its normal visibility for the new transition.
        ChildrenVisible(true);medal.Move(Model.MedalPosition.X,Model.MedalPosition.Y);
        if(current is null){current=new();current.Create(mWidth,mHeight);}
        bool wasInFrame=Graphics.IsSpriteBatchBegun();var g=Graphics.GetNew(current);
        try
        {
            g.Clear(Color.Transparent);suppressBackground=true;
            DrawAll(new(){mOverFlags=4,mUnderFlags=4,mIsOver=true},g);
        }
        finally{suppressBackground=false;g.EndOffscreen(wasInFrame);}
    }
    public override void Update(){base.Update();Model.Update(()=>ChildrenVisible(true));}
    public override void Draw(Graphics g)=>Model.Draw(mWidth,mHeight,Motion.Opacity,suppressBackground,BlitzBoardRenderer.Calls(g,_=>{}),
        (isNew,p,alpha)=>{var image=isNew?current:previous;if(image is null)return;g.SetColor(new Color(255,255,255,alpha));g.DrawImage(image,p.X,p.Y);},background,Res.FONT_TINY_TEXT.GetAscent());
    public override void SetVisible(bool visible){base.SetVisible(visible);if(text is not null)ChildrenVisible(true);} //0xcc7e0 restores child visibility.
    public override void Dispose(){previous?.Dispose();current?.Dispose();text.Dispose();medal.Dispose();base.Dispose();}
}
