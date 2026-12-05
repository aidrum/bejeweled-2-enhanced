namespace Sexy;

// Original plain notice0xf1594, shared slots16/18. This retains NoticeScreen
// base0xed614 and SimpleNotice's layout/motion/listener instead of an Alert.
public sealed class OriginalBlitzNoticeWidget : OriginalInterfaceWidget,ButtonListener
{
    private readonly OriginalImageControl background;
    private readonly OriginalFancyTextWidget text;
    private readonly OriginalPodButton ok;
    private readonly NativeBlitzNoticeTransitions motion;
    public NativeBlitzNoticeLayout? LayoutResult {get;private set;}
    public OriginalBlitzNoticeWidget(OriginalInterfaceHost host):base(host)
    {
        background=new(Res.IMAGE_ALERT_BG);AddWidget(background);
        text=new(Res.FONT_TEXT,Res.FONT_TINY_TEXT);AddWidget(text);
        ok=new(1002,this,Res.IMAGE_SMALL_BUTTONS,Res.IMAGE_SMALL_BUTTONS.GetCelRect(1),Res.IMAGE_SMALL_BUTTON_RING,"OK",Res.FONT_BUTTON);AddWidget(ok);
        motion=new(ok.SlideIn,ok.FadeOut,background.FadeIn,background.FadeOut,text.FadeIn,text.FadeOut,SetTransitionDuration);
    }
    protected override void SetupLayout(int state,uint role,int direction)
    {
        SetVisible(true);Resize(0,0,app.mWidth,app.mHeight);
        var image=Res.IMAGE_ALERT_BG;
        var heading=OriginalFancyTextWidget.Metrics(0,Res.FONT_TEXT);var body=OriginalFancyTextWidget.Metrics(1,Res.FONT_TINY_TEXT);
        if(state==17)
        {
            var coin=Res.IMAGE_COIN_CATCHER;
            LayoutResult=NativeBlitzNotice.LayoutCoinAward(mWidth,mHeight,ok.mHeight,new(image.mWidth,image.mHeight),
                app.BlitzAccount.Query(0xd0),app.BlitzAccount.CoinAwardMessage,new(0x2f6208,coin.mWidth,coin.mHeight),heading,body);
        }
        else
        {
            var content=state==16?("Update Available",app.BlitzAccount.UpdateMessage):
                NativeBlitzNotice.LimitContent(state,app.BlitzAccount.Query(state==25?0xdc:0xe8));
            LayoutResult=NativeBlitzNotice.Layout(mWidth,mHeight,ok.mHeight,new(image.mWidth,image.mHeight),content.Item1,content.Item2,heading,body);
        }
        text.Composition=LayoutResult.Text;
        ResizeChild(text,LayoutResult.TextFrame);ResizeChild(background,LayoutResult.Background);ResizeChild(ok,LayoutResult.Button);
    }
    private static void ResizeChild(Widget child,NativeSourceRect r)=>child.Resize(r.X,r.Y,r.Width,r.Height);
    protected override void BeginEntrance(int state,uint role,int direction)=>NativeBlitzNotice.Enter(motion);
    protected override void BeginExit(int state,uint role,int direction)=>NativeBlitzNotice.Exit(motion);
    public void ButtonDepress(int id)=>NativeBlitzNotice.Button(id,Screen.UiState,app.CompleteBlitzRound,
        ()=>app.BlitzAccount.Acknowledge(0xd8),app.OpenBlitz);
    public void ButtonPress(int id){} // Original listener vtable has no press handler.
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}
    public void ButtonMouseEnter(int id){}
    public void ButtonMouseLeave(int id){}
    public void ButtonMouseMove(int id,int x,int y){}
    public override void Dispose(){background.Dispose();text.Dispose();ok.Dispose();base.Dispose();}
}
