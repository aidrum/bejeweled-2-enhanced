namespace Sexy;

public sealed record BoardLayoutCalls(Action<bool> SetVisible,Action<int,int> Resize,
    NativeUiWidget First,NativeUiWidget Second,NativeUiWidget? Timer,NativeUiWidget? Auxiliary,
    Action<bool> SetTimerVisible,Action<string> ResetControl);

public sealed partial class CBoardBej2State
{
    public NativeSourceRect ProgressRect;

    // ARMv7 0x0000fc40, CBoardBej2 forwarder 0x000632c0. Ordinary mobile
    // modes only: Blitz retains its separate mode-9 layout branch. The native
    // shared spacing globals are represented by locals after their assignments.
    public void LayoutInterface(int width,int height,int direction,int horizontalBarHeight,
        int verticalBarWidth,BoardLayoutCalls calls)
    {
        if(PuzzleMode&&!CognitoMode)throw new InvalidOperationException("Puzzle uses its adapted HUD.");
        calls.SetVisible(true);calls.Resize(width,height);
        NativeAppWidth=width;NativeAppHeight=height;InputLayoutDirection=direction;
        TimerControlVisible=TimedMode;
        if(calls.Timer is not null)calls.SetTimerVisible(TimerControlVisible);
        BoardInputWidth=320;BoardInputHeight=320;
        int inset=unchecked((Math.Min(width,height)-320)/2);
        if(direction==0)
        {
            SpawnOffset100=inset;SpawnOffset104=unchecked(inset+45);
            ProgressRect=new(inset,unchecked(inset+45+320+5),320,horizontalBarHeight);
            if(calls.Auxiliary is not null && AuxiliaryControlVisible)calls.Auxiliary.Resize(ProgressRect);
            int centerY=unchecked(height-calls.First.Rect.Height+horizontalBarHeight);
            if(calls.Timer is null || !TimerControlVisible)
            {
                // SMULL with 0x66666667, ASR 33 and sign correction: width / 5.
                int centerX=width/5;
                CenterSize(calls.First,centerX,centerY,120,calls.First.Rect.Height);
                CenterSize(calls.Second,unchecked(width-centerX),centerY,120,calls.Second.Rect.Height);
            }
            else
            {
                var timer=calls.Timer.Rect;
                calls.Timer.Move(unchecked(width/2-timer.Width/2),unchecked(centerY-timer.Height/2));
                int available=unchecked(width-timer.Width),sideWidth=available/2;
                int centerX=unchecked((sideWidth-((available-(available>>31))>>31))>>1);
                CenterSize(calls.First,centerX,centerY,sideWidth,calls.First.Rect.Height);
                CenterSize(calls.Second,unchecked(width-centerX),centerY,sideWidth,calls.Second.Rect.Height);
            }
        }
        else
        {
            if(calls.Auxiliary is {} auxiliary)
            {var rect=auxiliary.Rect;auxiliary.Resize(rect with{Width=0,Height=0});}
            int top=80,hintSpacing=TimedMode?80:160,timerSpacing=TimedMode?80:0;
            SpawnOffset104=inset;
            SpawnOffset100=unchecked(width-inset-18-320-5);
            ProgressRect=new(unchecked(SpawnOffset100+320+5),inset,verticalBarWidth,320);
            // 0x00046004 supplies the mutable rectangle's current Y to Resize,
            // then advances Y by the selected spacing and zeroes its height.
            int y=unchecked(top+inset);
            calls.Second.Resize(new(unchecked(SpawnOffset100/2-60),y,120,calls.Second.Rect.Height));
            y=unchecked(y+hintSpacing);
            if(calls.Timer is not null && TimerControlVisible)
            {
                var timer=calls.Timer.Rect;
                calls.Timer.Resize(new(unchecked(SpawnOffset100/2-timer.Width/2),y,timer.Width,timer.Height));
                y=unchecked(y+timerSpacing);
            }
            if(calls.Auxiliary is not null && AuxiliaryControlVisible)
            {
                var rect=calls.Auxiliary.Rect;
                calls.Auxiliary.Resize(new(unchecked((calls.Second.Rect.Width>>1)+3),y,rect.Width,rect.Height));
            }
            calls.First.Resize(new(unchecked(SpawnOffset100/2-60),y,120,calls.First.Rect.Height));
        }
        calls.ResetControl("second");calls.ResetControl("first");
        if(calls.Timer is not null && TimerControlVisible)calls.ResetControl("timer");
        static void CenterSize(NativeUiWidget widget,int x,int y,int w,int h)
            =>widget.Resize(new(unchecked(x-w/2),unchecked(y-h/2),w,h));
    }
}
