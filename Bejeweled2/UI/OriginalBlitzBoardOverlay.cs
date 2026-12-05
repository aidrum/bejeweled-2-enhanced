namespace Sexy;

// Mode9 regions of the actual app overlay(slot5): board reveal0x1d630 /
//0x1d758 /0x1e3f0 and shared original announcement. Ordinary hyperspace and
// special tutorials retain their own hosts; there is no substitute countdown.
public sealed class OriginalBlitzBoardOverlay : OriginalInterfaceWidget
{
    public OriginalBoardAnnouncement Announcement {get;}=new(mobileFont:true);
    private readonly OriginalBlitzMovingText movingText=new();
    public void ShowMovingText(string text,int duration){Announcement.Reset();movingText.Show(text,duration);}
    private readonly NativeBoardIntro intro=new();
    private readonly Func<OriginalBlitzBoardScreen?> board;
    private OriginalBackdropLease? previous;
    public OriginalBlitzBoardOverlay(OriginalInterfaceHost host,Func<OriginalBlitzBoardScreen?> board):base(host)
    {this.board=board;mMouseVisible=false;mClip=false;}
    public void StartIntro(bool capture)
    {
        // Native0x1d630 retains GameApp::GetBackground0x36c58. It does not
        // capture a board framebuffer. False leaves the prior reference alone.
        if(capture){var next=app.BackdropImages.Retain(app.IsLandscape());ReleasePrevious();previous=next;}
        intro.Start(()=>host.State.BeginTransition(host.Calls));
    }
    private void ReleasePrevious(){previous?.Dispose();previous=null;}
    protected override void SetupLayout(int state,uint role,int direction){SetVisible(true);Resize(0,0,app.mWidth,app.mHeight);} //0x1e3ac.
    protected override void BeginEntrance(int state,uint role,int direction){} //0x1e39c ->empty0x461b0.
    protected override void BeginExit(int state,uint role,int direction){} //empty0x461b4.
    public override void Update()
    {
        UpdateFrameworkWidget();Screen.Tick=unchecked(Screen.Tick+1);
        if(board() is not {} active)return;
        Announcement.Update(active.Board,0);
        movingText.Update(active.Board);
        intro.Update(()=>active.Board.Tick,active.UpdateSession,
            key=>app.PlaySample(Res.Sound(Res.MainResourceGlobals.First(entry=>entry.Address==key).Name)),
            ReleasePrevious,()=>host.State.FinishTransition(host.Calls),active.BeginInterface,MarkDirty);
        MarkDirty();
    }
    public override void Draw(Graphics g)
    {
        if(board() is not {} active)return;Announcement.Draw(g,active.Board);movingText.Draw(g,active.Board);Image image=active.CurrentBackdrop;
        OriginalBoardIntroRenderer.Draw(g,app,intro,Screen.Tick,image,previous?.Image);
    }
    public override void Dispose(){Announcement.Dispose();movingText.Dispose();ReleasePrevious();base.Dispose();}
}
