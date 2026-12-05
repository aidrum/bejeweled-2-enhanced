namespace Sexy;

public sealed record BoardLevelCompleteCalls(bool HasWidgetManager,Action<string> DetachOverlay,
    Action<string> SafeDeleteOverlay,Action RemoveLevelCompleteWidget,
    Action<string,bool> SetControlVisible,Action PrepareTransitionSurface);

public sealed partial class CBoardBej2State
{
    public bool HasFirstLevelOverlay,HasSecondLevelOverlay; // +0xd1c,+0xd20

    // Complete entry/prefix of native 0x0006ad74, followed by its already
    // translated mesh/reset suffix. Native widget ownership remains in the host.
    public void BeginLevelCompleteTransition(BoardLevelCompleteCalls calls)
    {
        if(HasFirstLevelOverlay)
        {
            if(calls.HasWidgetManager)calls.DetachOverlay("first");
            calls.SafeDeleteOverlay("first");HasFirstLevelOverlay=false;
        }
        if(HasSecondLevelOverlay)
        {
            if(calls.HasWidgetManager)calls.DetachOverlay("second");
            calls.SafeDeleteOverlay("second");HasSecondLevelOverlay=false;
        }
        MarkTutorialSeen(0); // Native profile 0x00032928(profile,0).
        if(LevelCompleteWidget is not null){calls.RemoveLevelCompleteWidget();LevelCompleteWidget=null;}
        calls.SetControlVisible("first",false);calls.SetControlVisible("second",false);
        if(HasTimerControl){calls.SetControlVisible("timer",false);TimerControlVisible=false;}
        SelectedPiece=null;
        // Native +0xcc8 virtual +8 is called without clearing the pointer.
        // The surface adapter owns the platform-specific image operation.
        if(HasTransitionImage)calls.PrepareTransitionSurface();
        InitializeLevelCompleteTransition();
    }
}
