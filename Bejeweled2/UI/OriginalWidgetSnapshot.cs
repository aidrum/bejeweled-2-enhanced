using Microsoft.Xna.Framework;

namespace Sexy;

// WidgetTransition's single-widget paths0x5ebc0/0x5e964/0x60748/0x60658,
// Update0x5ff14 and Draw0x5f19c. Snapshot ownership uses MonoGame targets.
// Two-widget transitions, including the separate rotating preview, are not
// used by the original state0 offline lobby and remain separate paths.
public sealed class OriginalWidgetSnapshot : Widget
{
    private MemoryImage? image;
    private Widget? outgoing,incoming;
    private readonly NativeKeyInterpolator<NativePoint> oldPosition=NativeKeyInterpolators.Point(),newPosition=NativeKeyInterpolators.Point();
    private readonly NativeKeyInterpolator<float> oldAlpha=NativeKeyInterpolators.Float(),newAlpha=NativeKeyInterpolators.Float();
    private int tick,duration;
    public bool Busy=>incoming is not null||outgoing is not null; //0x5e940.
    public bool TransportBusy=>Busy&&tick>0; //0x5eddc, distinct predicate.
    public OriginalWidgetSnapshot(){SetVisible(false);mMouseVisible=false;}
    private void Setup(Widget target,bool enter,float end)
    {
        outgoing=enter?null:target;incoming=enter?target:null;tick=0;duration=unchecked((int)(end*100f));
        oldPosition.Clear();newPosition.Clear();oldAlpha.Clear();newAlpha.Clear();
        Resize(target.mX,target.mY,target.mWidth,target.mHeight);
        if(image is null||image.mWidth<mWidth||image.mHeight<mHeight)
        {image?.Dispose();image=new();image.Create(mWidth,mHeight);}
        bool wasInFrame=Graphics.IsSpriteBatchBegun();var g=Graphics.GetNew(image);
        try{g.Clear(Color.Transparent);target.DrawAll(new(){mOverFlags=12,mUnderFlags=12,mIsOver=true},g);}
        finally{g.EndOffscreen(wasInFrame);}
        target.SetVisible(false);SetVisible(true);
        if(mParent!=target.mParent){mParent?.RemoveWidget(this);target.mParent.AddWidget(this);}
        mParent!.PutBehind(this,target);
    }
    public void Show(Widget target,int direction,float start,float end)
    {
        Setup(target,true,end);NativePoint destination=new(target.mX,target.mY);
        NativePoint outside=direction switch{0=>new(target.mParent.mWidth,target.mY),1=>new(-target.mWidth,target.mY),
            2=>new(target.mX,-target.mHeight),3=>new(target.mX,target.mParent.mHeight),_=>destination};
        newPosition.SetKey(unchecked((int)(start*100f)),outside,false,true);newPosition.SetKey(duration,destination,true,true);
    }
    public void Hide(Widget target,float start,float end)
    {Setup(target,false,end);oldAlpha.SetKey(unchecked((int)(start*100f)),1,false,true);oldAlpha.SetKey(duration,0,false,true);}
    public void Dismiss()=>mParent?.RemoveWidget(this);
    public override void Update()
    {
        tick=unchecked(tick+1);
        if(tick==duration){incoming?.SetVisible(true);SetVisible(false);outgoing=null;incoming=null;}
        else if(incoming is not null)goto Incoming;
        if(!oldPosition.Empty){var p=oldPosition.Tick((float)tick);Move(p.X,p.Y);}
        Incoming:
        if(outgoing is null&&!newPosition.Empty){var p=newPosition.Tick((float)tick);Move(p.X,p.Y);}
        MarkDirty();
    }
    public override void Draw(Graphics g)
    {
        if(image is null)return;var alpha=incoming is null?oldAlpha:newAlpha;
        if(!alpha.Empty){g.SetColor(new Color(255,255,255,unchecked((int)(alpha.Tick((float)tick)*255f))));g.SetColorizeImages(true);}
        g.DrawImage(image,0,0);
    }
    public override void Dispose(){image?.Dispose();image=null;base.Dispose();}
}
