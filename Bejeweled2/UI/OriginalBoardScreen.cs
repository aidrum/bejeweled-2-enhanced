namespace Sexy;

// App screen ownership for the translated board. Native Board::SetState
// 0x0000f848 retains and visibly pauses the board behind the options screen.
public sealed class OriginalBoardScreen : OriginalInterfaceWidget
{
    public OriginalBoardView View {get;}
    private readonly OriginalOrdinaryBoardOverlay overlay;
    public OriginalBoardScreen(OriginalInterfaceHost host,OriginalOrdinaryBoardOverlay overlay):base(host)
    {
        this.overlay=overlay;View=new(host.App);AddWidget(View);
    }
    public void StartBoard(MobileGameMode mode,bool resume)=>View.StartBoard(mode,resume);
    protected override void SetupLayout(int state,uint role,int direction)
    {SetVisible(true);Resize(0,0,app.mWidth,app.mHeight);View.LayoutBoard(direction);}
    protected override void BeginEntrance(int state,uint role,int direction)
    {SetVisible(false);overlay.StartIntro(NativeBoardIntro.RetainsBackground(Screen.UiState));}
    public void BeginInterface(){SetVisible(true);View.BeginInterface();}
    protected override void BeginExit(int state,uint role,int direction)=>SetVisible(false);
    public override void SetUiState(int state,uint role,int direction)
    {
        if(role==1 && Screen.Role==uint.MaxValue)
        {View.BeginInterface();View.Board?.Unpause(true);}
        else if(Screen.Role==1 && role==uint.MaxValue)
        {View.EndInterface();View.Board?.Pause(true,false);}
        base.SetUiState(state,role,direction);
    }
    public override void Dispose(){View.Dispose();base.Dispose();}
}
