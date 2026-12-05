using Microsoft.Xna.Framework;

namespace Sexy;

// Resource/widget binding for ConnectionStatusBarWidget0xec9bc. Retired SDK
// actions are supplied separately; this widget does not create an SDK session.
public sealed class OriginalBlitzConnectionBar : OriginalInterfaceControl
{
    private readonly OriginalLabelWidget label;
    private readonly FadingButton refresh,login;
    private readonly Spinner spinner;
    private readonly NativeBlitzConnectionBarCalls calls;
    private readonly Func<int> state;
    public OriginalBlitzConnectionBar(ButtonListener listener,Func<int> state,Func<bool> sessionValid,Func<bool> offline,bool localFeatures=false)
    {
        this.state=state;Resize(0,0,Res.IMAGE_BG_STATUS_BAR.mWidth,Res.IMAGE_BG_STATUS_BAR.mHeight);
        label=new("",Res.FONT_TINY_TEXT){mMouseVisible=false};label.Move(8,6);AddWidget(label);
        refresh=new(4,listener,Res.IMAGE_REFRESH_BUTTON_UNSELECTED,Res.IMAGE_REFRESH_BUTTON_SELECTED);AddWidget(refresh);
        // Constructor0x5a6a4 uses refresh-image geometry even though the
        // logged-out image selected by0x5a5e4 is two pixels taller.
        bool valid=sessionValid();
        login=new(valid?1005:1004,listener,valid?Res.IMAGE_LOGOUT_UNSELECTED:Res.IMAGE_LOGIN_UNSELECTED,
            valid?Res.IMAGE_LOGOUT_SELECTED:Res.IMAGE_LOGIN_SELECTED);
        login.Resize(0,0,Res.IMAGE_REFRESH_BUTTON_UNSELECTED.mWidth,Res.IMAGE_REFRESH_BUTTON_UNSELECTED.mHeight);AddWidget(login);
        spinner=new();AddWidget(spinner);
        Widget Child(int id)=>id switch{0x120=>refresh,0x124=>login,0x128=>spinner,_=>throw new ArgumentOutOfRangeException(nameof(id))};
        calls=new(id=>{var w=Child(id);return new(w.mX,w.mY,w.mWidth,w.mHeight);},(id,x,y)=>Child(id).Move(x,y),
            text=>label.Text=localFeatures?"Offline":text,(id,show,animate)=>((FadingButton)Child(id)).Show(show&&!localFeatures,animate),
            (show,animate)=>spinner.Show(show&&!localFeatures,animate),sessionValid,offline);
        Layout();
    }
    // InterfaceControl::IsVisible0x5c140 tests the entire attachment chain.
    private bool AttachedAndVisible()
    {
        if(mWidgetManager is null||!mVisible)return false;
        for(WidgetContainer? p=mParent;p is Widget w;p=w.mParent)if(!w.mVisible)return false;
        return true;
    }
    public void Layout()=>NativeBlitzConnectionBar.Layout(mWidth,state(),AttachedAndVisible(),calls);
    public void RefreshState()=>NativeBlitzConnectionBar.SetState(mWidth,state(),AttachedAndVisible(),calls);
    public override void Draw(Graphics g)=>NativeBlitzConnectionBar.Draw(Motion.Opacity,BlitzBoardRenderer.Calls(g,_=>{}));

    private sealed class FadingButton(int id,ButtonListener listener,Image normal,Image selected)
        : OriginalBitmapButton(id,listener,normal,selected)
    {
        private readonly NativeBitmapButtonVisibility visibility=new();
        public void Show(bool show,bool animate)=>visibility.Set(show,animate,SetDisabled,SetVisible,value=>Motion.Opacity=value);
        public override void Update()
        {
            base.Update();visibility.Update(mVisible,Motion.Opacity,.04f,SetVisible,value=>Motion.Opacity=value);
            // .04f/0x3d23d70a: original initializer0x7d94 writes global0x33bc58.
        }
    }
    private sealed class Spinner : OriginalInterfaceControl
    {
        private readonly NativeBlitzSpinner model=new();
        public Spinner(){Resize(0,0,Res.IMAGE_THROBBER.GetCelWidth(),Res.IMAGE_THROBBER.GetCelHeight());mMouseVisible=false;}
        public void Show(bool show,bool animate)=>model.Set(show,animate,mVisible,SetVisible,SetDisabled,value=>Motion.Opacity=value);
        public override void Update()
        {base.Update();model.Update(mVisible,mDisabled,Motion.Opacity,.04f,SetVisible,value=>Motion.Opacity=value);} //0xb014 ->0x33e150.
        public override void Draw(Graphics g)
        {
            base.Draw(g);int alpha=unchecked((int)(Motion.Opacity*255f));if(!mVisible||alpha<=0)return;
            g.SetColorizeImages(true);g.SetColor(new Color(255,255,255,alpha));g.DrawImageAnim(Res.IMAGE_THROBBER,0,0,model.Frame);
        }
    }
}
