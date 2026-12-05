namespace Sexy;

// Shared native Board::Enter0xf788 / overlay0x1d630, 0x1d758, 0x1e3f0.
// The ordinary board uses this reveal too, before its own HUD entrance.
public sealed class OriginalOrdinaryBoardOverlay:OriginalInterfaceWidget
{
    private readonly Func<OriginalBoardScreen?> board;
    private readonly NativeBoardIntro intro=new();
    private OriginalBackdropLease? previous;
    public OriginalOrdinaryBoardOverlay(OriginalInterfaceHost host,Func<OriginalBoardScreen?> board):base(host)
    {this.board=board;mMouseVisible=false;mClip=false;}
    public void StartIntro(bool retain)
    {
        var next=retain?app.BackdropImages.Retain(app.IsLandscape()):app.RetainDisplayedMenuBackdrop();
        ReleasePrevious();previous=next;
        intro.Start(()=>host.State.BeginTransition(host.Calls));
    }
    private void ReleasePrevious(){previous?.Dispose();previous=null;}
    protected override void SetupLayout(int state,uint role,int direction){SetVisible(true);Resize(0,0,app.mWidth,app.mHeight);}
    protected override void BeginEntrance(int state,uint role,int direction){}
    protected override void BeginExit(int state,uint role,int direction){}
    public override void Update()
    {
        UpdateFrameworkWidget();Screen.Tick=unchecked(Screen.Tick+1);
        if(board() is not {} active||active.View.Board is not {} state)return;
        intro.Update(()=>state.Tick,active.View.UpdateSession,
            key=>app.PlaySample(Res.Sound(Res.MainResourceGlobals.First(entry=>entry.Address==key).Name)),
            ReleasePrevious,()=>host.State.FinishTransition(host.Calls),active.BeginInterface,MarkDirty);
        MarkDirty();
    }
    public override void Draw(Graphics g)
    {
        if(board()?.View.CurrentBackdrop is not {} image)return;
        OriginalBoardIntroRenderer.Draw(g,app,intro,Screen.Tick,image,previous?.Image);
    }
    private static TRect Rect(NativeSourceRect r)=>new(r.X,r.Y,r.Width,r.Height);
    public override void Dispose(){ReleasePrevious();base.Dispose();}
}
