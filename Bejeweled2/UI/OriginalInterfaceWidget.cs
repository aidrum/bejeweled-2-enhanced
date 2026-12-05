namespace Sexy;

public sealed record OriginalInterfaceHost(Bejeweled2App App,NativeInterfaceApp State,NativeInterfaceAppCalls Calls);

// Shared host binding for the original InterfaceWidget. The app owns screen
// slots and transition coordination; each screen owns its native layout/draw.
public abstract class OriginalInterfaceWidget : Widget
{
    public NativeInterfaceScreen Screen {get;}=new();
    protected readonly Bejeweled2App app;
    protected readonly OriginalInterfaceHost host;
    private readonly NativeInterfaceScreenCalls calls;
    private bool highResolutionArtwork=true;
    public override bool? UseArtworkOverrides=>highResolutionArtwork&&!app.Preferences.IosGraphics;
    protected OriginalInterfaceWidget(OriginalInterfaceHost host)
    {
        this.host=host;app=host.App;mClip=false;
        calls=new(SetDisabled,()=>mParent is not null,()=>app.mWidgetManager.AddWidget(this),
            SetupLayout,BeginEntrance,BeginExit,()=>app.mWidgetManager.RemoveWidget(this),
            ()=>host.State.BeginTransition(host.Calls),()=>host.State.FinishTransition(host.Calls));
    }
    public virtual void SetUiState(int state,uint role,int direction)
    {
        // Keep an exiting screen's own set until it is detached. In
        // particular the main menu and Blitz can overlap during a fade.
        if(role==1)highResolutionArtwork=!app.UsesBlitzArtwork(state);
        Screen.SetState(state,role,direction,calls);
    }
    public virtual void CompleteUiTransition(int state)=>Screen.CompleteTransition(calls);
    public void RefreshViewportLayout()=>Screen.ChangeOrientation(Screen.LayoutDirection,calls);
    protected void SetTransitionDuration(float seconds)=>Screen.BeginTransition(seconds,calls);
    // Blitz's own DoUpdate invokes the native InterfaceWidget update. Its
    // outer widget must not advance that same interface clock a second time.
    protected void UpdateFrameworkWidget()=>base.Update();
    protected abstract void SetupLayout(int state,uint role,int direction);
    protected abstract void BeginEntrance(int state,uint role,int direction);
    protected abstract void BeginExit(int state,uint role,int direction);
    public override void InterfaceOrientationChanged(UI_ORIENTATION orientation)
    {
        // Original0x462c8 traverses children first, then lays out any active
        // or retained screen without replaying its entrance/state transition.
        base.InterfaceOrientationChanged(orientation);
        Screen.ChangeOrientation(app.OrientationIsLandscape(orientation)?1:0,calls);
    }
    public override void SetDisabled(bool disabled)
    {
        base.SetDisabled(disabled);
        foreach(Widget child in mWidgets)child.SetDisabled(disabled); // Native recursive override 0x00046274.
    }
    public override void Update()
    {
        // Screen.Update owns the mirrored native +0x20 tick. Framework base
        // bookkeeping is separate; both advance once per original Update call.
        base.Update();Screen.Update(calls);
    }
}
