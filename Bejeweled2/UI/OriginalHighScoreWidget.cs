namespace Sexy;

// Native HighScoreDialog 0x0005e3ec and its original Back/Reset cells.
public sealed class OriginalHighScoreWidget : OriginalInterfaceWidget,ButtonListener
{
    private readonly OriginalPodButton back,reset;
    private readonly OriginalScoresWidget scores;
    private readonly NativeHighScoreLayoutCalls layout;
    private readonly NativeHighScoreTransitionCalls transitions;
    public OriginalHighScoreWidget(OriginalInterfaceHost host):base(host)
    {
        back=new(0,this,Res.IMAGE_SMALL_BUTTONS,new(105,0,105,52),Res.IMAGE_SMALL_BUTTON_RING,"BACK",Res.FONT_BUTTON);AddWidget(back);
        reset=new(1,this,Res.IMAGE_SMALL_BUTTONS,new(105,52,105,52),Res.IMAGE_SMALL_BUTTON_RING,"RESET",Res.FONT_BUTTON);AddWidget(reset);
        scores=new(app);AddWidget(scores);
        NativeUiWidget Geometry(Widget w)=>new(()=>new(w.mX,w.mY,w.mWidth,w.mHeight),r=>w.Resize(r.X,r.Y,r.Width,r.Height),w.Move);
        layout=new(SetVisible,(w,h)=>Resize(0,0,w,h),Geometry(back),Geometry(reset),Geometry(scores),scores.Setup,scores.LayoutScores);
        OriginalPodButton Button(int id)=>id==0?back:reset;
        transitions=new((id,d,s,e)=>Button(id).SlideIn(d,s,e),(id,s,e)=>Button(id).FadeOut(s,e),scores.SlideIn,scores.FadeOut,SetTransitionDuration);
    }
    protected override void SetupLayout(int state,uint role,int direction)=>NativeHighScoreScreen.Layout(app.mWidth,app.mHeight,direction,layout);
    protected override void BeginEntrance(int state,uint role,int direction)=>NativeHighScoreScreen.Enter(transitions);
    protected override void BeginExit(int state,uint role,int direction)=>NativeHighScoreScreen.Exit(transitions);
    public void ButtonDepress(int id)=>NativeHighScoreScreen.Button(id,Screen.UiState,app.ShowResetScores,app.SetUiState);
    public void ButtonPress(int id)=>app.PlaySample(Res.SOUND_CLICK);
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}
    public void ButtonMouseEnter(int id){}
    public void ButtonMouseLeave(int id){}
    public void ButtonMouseMove(int id,int x,int y){}
}
