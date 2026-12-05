namespace Sexy;

public sealed record BoardInterfaceCalls(Action<string> ResetControl,
    Action<string,int,float,float> TransitionControl,Action<string> UpdateControl,
    Action<float,float> TransitionAuxiliary,Action<int,int,int,int> ResizeBackdrop,
    Action InterfaceHook,Action<bool> SetVisible);

public sealed partial class CBoardBej2State
{
    public bool TimerControlVisible,HasAuxiliaryControl,AuxiliaryControlVisible;

    // ARMv7 0x0000f57c, forwarder 0x000624e8. Original intro uses the basic
    // FAST_TO_SLOW ramp, with an output range from 360 down to zero.
    public void BeginInterfaceTransition(BoardInterfaceCalls calls)
    {
        calls.ResetControl("second");calls.ResetControl("first");
        if(HasTimerControl && TimerControlVisible)calls.ResetControl("timer");
        InterfaceCurve.OutMin=360;InterfaceCurve.OutMax=0;
        InterfaceCurve.SetInVal(0);InterfaceCurve.Mode=0;InterfaceCurve.Ramp=3;
        if(HasBackdrop)calls.ResizeBackdrop(0,0,0,0);
        float timer=.2f,first=.35f,speed=.7f;
        if(InputLayoutDirection!=0){timer=0;first=0;speed=.5f;}
        calls.TransitionControl("second",1,0,speed);
        calls.TransitionControl("first",1,first,speed);
        calls.UpdateControl("second");calls.UpdateControl("first");
        if(HasTimerControl && TimerControlVisible)
        {
            calls.TransitionControl("timer",1,timer,speed);calls.UpdateControl("timer");
        }
        if(HasAuxiliaryControl && AuxiliaryControlVisible)calls.TransitionAuxiliary(timer,speed);
        calls.InterfaceHook();calls.SetVisible(true);FieldB8=0; // +0x1a4: 0x00061330 is empty.
    }

    // ARMv7 0x0000f4a0, invoked by Board::SetState 0x0000f848 when role
    // changes 1 -> -1. The control fade and curve keep updating while paused.
    public void EndInterfaceTransition(Action<string,float,float> fadeControl)
    {
        InterfaceCurve.OutMin=0;InterfaceCurve.OutMax=360;
        InterfaceCurve.SetInVal(0);InterfaceCurve.Mode=0;InterfaceCurve.Ramp=2;
        fadeControl("first",0,.5f);fadeControl("second",0,.5f);
        if(HasTimerControl && TimerControlVisible)fadeControl("timer",0,.5f);
        if(HasAuxiliaryControl && AuxiliaryControlVisible)fadeControl("auxiliary",0,.5f);
        FieldB8=2;
    }
}
