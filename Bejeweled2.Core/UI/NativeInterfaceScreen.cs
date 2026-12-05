namespace Sexy;

public sealed record NativeInterfaceScreenCalls(Action<bool> SetDisabled,Func<bool> HasParent,Action Attach,
    Action<int,uint,int> Layout,Action<int,uint,int> BeginEntrance,Action<int,uint,int> BeginExit,
    Action Detach,Action TransitionStarted,Action TransitionFinished);

// Sexy::InterfaceWidget's original state machine. Platform widget ownership,
// recursive disabling and app's outstanding-transition count remain services.
public sealed class NativeInterfaceScreen
{
    public int Tick; // Widget +0x20
    public int UiState,LayoutDirection; // +0x7c,+0x84
    public uint Role; // +0x80: original unsigned transition-role arithmetic.
    public int TransitionStartTick,TransitionEndTick; // +0x88,+0x8c
    public bool TransitionActive; // +0x90

    // InterfaceWidget0x462c8, after WidgetContainer has notified children.
    // Retained role -1 also lays out; role zero only stores the direction.
    // SetupLayout sees the preceding direction in +0x84 until it returns.
    public void ChangeOrientation(int direction,NativeInterfaceScreenCalls calls)
    {
        if(Role!=0)calls.Layout(UiState,Role,direction);
        LayoutDirection=direction;
    }

    // Complete native 0x0004606c. In particular, even a repeated role disables
    // the screen and stores the new state; completion is app-coordinated.
    public void SetState(int state,uint role,int direction,NativeInterfaceScreenCalls calls)
    {
        TransitionActive=true;calls.SetDisabled(true);
        uint absent=role<=1?unchecked(1-role):0;
        uint changed=Role==0?absent^1:absent;
        if(changed!=0)
        {
            if(absent==0)
            {
                if(!calls.HasParent())calls.Attach();
                calls.Layout(state,role,direction);calls.BeginEntrance(state,role,direction);
            }
            else calls.BeginExit(state,0,direction);
        }
        UiState=state;Role=role;LayoutDirection=direction;
    }

    // Native 0x000464f0: single-precision seconds*100 and signed addition.
    public void BeginTransition(float seconds,NativeInterfaceScreenCalls calls)
    {
        TransitionStartTick=Tick;TransitionEndTick=unchecked((int)(seconds*100f)+Tick);calls.TransitionStarted();
    }

    // Native 0x00046244, after base Widget::Update increments the tick.
    public void Update(NativeInterfaceScreenCalls calls)
    {
        Tick=unchecked(Tick+1);
        if(TransitionEndTick==Tick)calls.TransitionFinished();
    }

    // Complete 0x00046158. Role -1 is a retained native sentinel and does not
    // enable input. Role zero removes the screen from its current parent.
    public void CompleteTransition(NativeInterfaceScreenCalls calls)
    {
        TransitionActive=false;
        if(Role==0){if(calls.HasParent())calls.Detach();}
        else if(Role!=uint.MaxValue)calls.SetDisabled(false);
    }
}
