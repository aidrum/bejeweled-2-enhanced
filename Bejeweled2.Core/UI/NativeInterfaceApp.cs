namespace Sexy;

public sealed record NativeInterfaceAppCalls(Func<int,bool> HasScreen,Action<int,int,uint,int> SetScreenState,
    Action<int,int> CompleteScreenTransition,Action<bool> SetInputLocked,
    Action<bool> SetPolicyA,Action<int> SetPolicyB,Action NotifyWidgetManager);

// GameApp's original UI dispatcher. These fields correspond to app +0x1d4,
// +0x1d8 and +0x23c. Screen/control implementations remain separate widgets.
public sealed class NativeInterfaceApp
{
    public int State,LayoutDirection,OutstandingTransitions;

    // GameApp0x36124 queries a screen slot in the state's role table. A
    // retained role(-1) is present too; these arguments are not state IDs.
    public static bool HasScreenRole(int state,int slot)=>unchecked((uint)state)<39u&&
        unchecked((uint)slot)<24u&&NativeInterfaceTables.Roles[state][slot]!=0;

    // App orientation0x36458 calls virtual OrientationIsLandscape0x15ad7c
    // and stores +0x1d8 before forwarding to the framework. UIKit's physical
    // upside-down transform is supplied by the platform orientation adapter.
    public void SetOrientation(int orientation)
    {LayoutDirection=unchecked((uint)(orientation-3))<2u?1:0;}

    // Complete native 0x00036574. Screen callbacks may begin transitions or
    // change app state, so retain live State reads in the completion loop.
    public void SetState(int state,NativeInterfaceAppCalls calls)
    {
        int previous=State;
        if(previous!=state)
        {
            State=state;
            for(int slot=0;slot<24;slot++)
                if(calls.HasScreen(slot))calls.SetScreenState(slot,state,unchecked((uint)NativeInterfaceTables.Roles[state][slot]),LayoutDirection);
            if(OutstandingTransitions==0)CompleteScreens(calls);
            byte a=NativeInterfaceTables.PolicyA[state];
            if(NativeInterfaceTables.PolicyA[previous]!=a)calls.SetPolicyA(a!=0);
            byte b=NativeInterfaceTables.PolicyB[state];
            if(NativeInterfaceTables.PolicyB[previous]!=b)calls.SetPolicyB(b^1);
        }
        calls.NotifyWidgetManager();
    }

    // Native 0x00036434: only the first outstanding transition locks input.
    public void BeginTransition(NativeInterfaceAppCalls calls)
    {
        OutstandingTransitions=unchecked(OutstandingTransitions+1);
        if(OutstandingTransitions==1)calls.SetInputLocked(true);
    }

    // Native 0x000363dc: completion is coordinated across every existing screen.
    public void FinishTransition(NativeInterfaceAppCalls calls)
    {
        OutstandingTransitions=unchecked(OutstandingTransitions-1);
        if(OutstandingTransitions!=0)return;
        CompleteScreens(calls);calls.SetInputLocked(false);
    }
    private void CompleteScreens(NativeInterfaceAppCalls calls)
    {
        for(int slot=0;slot<24;slot++)if(calls.HasScreen(slot))calls.CompleteScreenTransition(slot,State);
    }
}
