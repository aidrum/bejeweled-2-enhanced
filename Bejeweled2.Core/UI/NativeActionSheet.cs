namespace Sexy;

// SimpleDialog's original bottom sheet. Rich-text/image construction remains a
// host service; supplied content/control heights are measured by original fonts.
public sealed class NativeActionSheet
{
    public NativeSourceRect Viewport,Frame;
    public bool Presenting;
    public int Duration,Tick,Alpha,Result=-1;
    public NativeKeyInterpolator<NativePoint> Position {get;}=NativeKeyInterpolators.Point();
    public NativeKeyInterpolator<int> Opacity {get;}=NativeKeyInterpolators.Int();

    // Native 0x00059824, no title/image/content branches used by quit sheet.
    // Insets (20,20,20,20) are initialized at 0x00008068 / 0x0000c578.
    public void Layout(int width,int height,IReadOnlyList<NativeUiWidget> buttons,NativeUiWidget? cancel,int? titleHeight=null,NativeUiWidget? destructive=null)
    {
        Viewport=new(0,0,width,height);int y=unchecked(height+20),innerWidth=unchecked(width-40);
        if(titleHeight is {} title)y=unchecked(y+title+8); // Native title widget, +0xd4.
        if(destructive is not null){int h=destructive.Rect.Height;destructive.Resize(new(20,y,innerWidth,h));y=unchecked(y+h+8);} // +0xc0.
        foreach(var button in buttons){int h=button.Rect.Height;button.Resize(new(20,y,innerWidth,h));y=unchecked(y+h+8);}
        if(buttons.Count>1)y=unchecked(y+12);
        if(cancel is not null){int h=cancel.Rect.Height;cancel.Resize(new(20,y,innerWidth,h));y=unchecked(y+h+20);}
        Frame=new(0,unchecked(height-y),width,y);
    }

    // Native 0x00059a80. Layout/SetDisabled/modal attach are services.
    public bool Present()
    {
        Presenting=true;if(Tick!=0)return false;
        Duration=25;Tick=0;
        Position.SetKey(0,new(0,0),false,true);Position.SetKey(Duration,new(Frame.X,Frame.Y),true,true);
        Opacity.SetKey(0,0,false,true);Opacity.SetKey(Duration,192,false,true);
        Result=-1;return true;
    }
    public void Dismiss()=>Presenting=false; // Native 0x00059524.

    // Complete native 0x0005953c. Keys are traversed backwards on dismissal,
    // including native Tick -1 before detach/listener notification.
    public void Update(bool hasParent,Action<int,int> move,Action<bool> setDisabled,Action complete)
    {
        if(!hasParent)return;
        if(Presenting)
        {
            if(Tick>=Duration)return;
            Tick=unchecked(Tick+1);Apply();if(Tick==Duration)setDisabled(false);
        }
        else if(Tick>=0)
        {
            Tick=unchecked(Tick-1);Apply();if(Tick==-1){Tick=0;complete();}
        }
        void Apply(){NativePoint p=Position.Tick(Tick);move(p.X,p.Y);Alpha=Opacity.Tick(Tick);}
    }
}
