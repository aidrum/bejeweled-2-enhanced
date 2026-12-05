namespace Sexy;

public sealed record BlitzLayoutCalls(Action<bool> SetVisible,Action<NativeSourceRect> Resize,
    NativeUiWidget Menu,NativeUiWidget Hint,NativeUiWidget? Label,Func<bool> LabelVisible,Action<string> ResetControl);

public sealed partial class CBoardBej3State
{
    // Shared Board0xf57c, reached through Blitz forwarder0x89e24. The mode9
    // constructor supplies Menu/Hint and label+fc; it has no timer-button+f8.
    public void BeginInterfaceTransition(int direction,bool labelVisible,BoardInterfaceCalls calls)
    {
        calls.ResetControl("second");calls.ResetControl("first");var curve=CurveAt(0x144);
        curve.OutMin=360;curve.OutMax=0;curve.SetInVal(0);curve.Mode=0;curve.Ramp=3;
        if(Int(0xbc)!=0)calls.ResizeBackdrop(0,0,0,0);
        float labelStart=direction==0?.2f:0,menuStart=direction==0?.35f:0,end=direction==0?.7f:.5f;
        calls.TransitionControl("second",1,0,end);calls.TransitionControl("first",1,menuStart,end);
        calls.UpdateControl("second");calls.UpdateControl("first");
        if(labelVisible)calls.TransitionAuxiliary(labelStart,end);
        calls.InterfaceHook();calls.SetVisible(true);Int(0xb8,0);
    }
    // Shared end0xf4a0. Actual pause flags/counters are separate0x889e4.
    public void EndInterfaceTransition(bool labelVisible,Action<string,float,float> fade)
    {
        var curve=CurveAt(0x144);curve.OutMin=0;curve.OutMax=360;curve.SetInVal(0);curve.Mode=0;curve.Ramp=2;
        fade("first",0,.5f);fade("second",0,.5f);if(labelVisible)fade("auxiliary",0,.5f);Int(0xb8,2);
    }
    // Actual mode9 branch of shared Board layout0xfc40, followed by Blitz's
    // override0x89fcc. The native Blitz constructor has no timer-button+0xf8;
    // label+0xfc is its timer/status text, not an ordinary pause button.
    public void LayoutInterface(int width,int height,int direction,int horizontalBarHeight,int verticalBarWidth,BlitzLayoutCalls calls)
    {
        calls.SetVisible(true);Byte(0x48,1);Resize();Int(0x108,320);Int(0x10c,320);
        int inset=unchecked((Math.Min(width,height)-320)/2);
        if(direction==0)
        {
            Int(0x100,inset);Int(0x104,unchecked(inset+45));
            Rect(inset,unchecked(inset+45+320+5),320,horizontalBarHeight);
            if(calls.Label is {} label&&calls.LabelVisible())label.Resize(ProgressRectangle);
            int y=unchecked(height-calls.Menu.Rect.Height-horizontalBarHeight),margin=width/32;
            calls.Menu.Move(margin,y);calls.Hint.Move(unchecked(width-calls.Hint.Rect.Width-margin),y);
        }
        else
        {
            if(calls.Label is {} label){var r=label.Rect;label.Resize(r with{Width=0,Height=0});}
            int hintSpacing=SignedFloatWord(320f/2.75f);
            int bottomSpacing=unchecked(SignedFloatWord((float)calls.Menu.Rect.Height*.125f)+calls.Hint.Rect.Height);
            int labelSpacing=SignedFloatWord((float)calls.Menu.Rect.Height*.16f);
            Int(0x104,inset);Int(0x100,unchecked(width-inset-18-320-5));
            Rect(unchecked(Int(0x100)+320+5),inset,verticalBarWidth,320);
            // Original scalar constant0x10304 is -1.7f. Globals0x33a3c0,
            // 0x33a3bc and0x33a3c4 hold top, inter-control and bottom spacing.
            float half=Int(0x100)/2;float offset=(float)calls.Hint.Rect.Width/-1.7f;
            int x=SignedFloatWord(half+offset),y=unchecked(hintSpacing+inset);var hint=calls.Hint.Rect;
            calls.Hint.Resize(new(x,y,hint.Width,hint.Height));y=unchecked(y+bottomSpacing);
            if(calls.Label is {} visible&&calls.LabelVisible())
            {var r=visible.Rect;y=unchecked(y+labelSpacing);visible.Resize(new(unchecked(x+(calls.Hint.Rect.Width>>1)),y,r.Width,r.Height));}
            var menu=calls.Menu.Rect;calls.Menu.Resize(new(x,unchecked(height-menu.Height-5),menu.Width,menu.Height));
        }
        calls.ResetControl("hint");calls.ResetControl("menu");Resize();
        PointsManager.Storage.Int(0x88,Int(0x100));PointsManager.Storage.Int(0x8c,Int(0x104));
        void Rect(int x,int y,int w,int h){Int(0x110,x);Int(0x114,y);Int(0x118,w);Int(0x11c,h);}
        void Resize(){calls.Resize(new(0,0,width,height));Int(0x24,0);Int(0x28,0);Int(0x2c,width);Int(0x30,height);}
    }
    public NativeSourceRect ProgressRectangle=>new(Int(0x110),Int(0x114),Int(0x118),Int(0x11c));

    // Complete ButtonDepress0x96848. Menu uses the original app interface5;
    // pause/unpause are the actual Blitz virtual bodies, not ordinary rules.
    public void ButtonDepress(int id,Func<bool> cheats,Action markDirty,Action<int> setInterface)
    {
        if(Int(0xb8)==4)return;
        if(id==1)
        {
            if((Int(0x1574)!=0||LightningStorms.Count!=0)&&!cheats())return;
            Byte(0x1578,0);ShowHint(cheats);
        }
        else if(id==3){if(Int(0xa8)<1)Pause(true,true,markDirty);else Unpause(true,markDirty);}
        else if(id==0)
        {
            Byte(0x1598,0);Int(0x1608,0);Int(0x160c,0);
            CurveAt(0x159c).SetCurve("b+0,1,0,1,####         ~~###"); //0x2b65e4.
            setInterface(5);
        }
    }
    // Complete Pause0x889e4 and Unpause0x88a68, including original dirty
    // request order, signed counters and unconditional final visible flags.
    public void Pause(bool controls,bool visible,Action markDirty)
    {
        if(Int(0xa8)==0)markDirty();
        if(controls){if(Int(0xb0)==0)markDirty();Int(0xb0,unchecked(Int(0xb0)+1));}
        Int(0xa8,unchecked(Int(0xa8)+1));if(visible)Float(0x1b8,0);Byte(0x1158,1);
    }
    public void Unpause(bool controls,Action markDirty)
    {
        if(controls&&Int(0xb0)>0){Int(0xb0,unchecked(Int(0xb0)-1));if(Int(0xb0)==0)markDirty();}
        if(Int(0xa8)>0)Int(0xa8,unchecked(Int(0xa8)-1));Byte(0x1158,0);Float(0x1b8,1);
    }
}
