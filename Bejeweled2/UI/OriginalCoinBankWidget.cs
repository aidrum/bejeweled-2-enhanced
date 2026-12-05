namespace Sexy;

// Framework/resource binding for the actual lobby CoinBankWidget.
public sealed class OriginalCoinBankWidget : OriginalInterfaceControl
{
    public NativeCoinBank Model {get;}
    private readonly OriginalBitmapButton? add;
    private readonly NativeCoinBankLayoutCalls layout;
    private readonly Func<int> balance;
    private readonly Func<bool> costAvailable;
    private bool storeAvailable=true;
    public OriginalCoinBankWidget(int id,ButtonListener listener,Func<int> balance,bool addButton,bool showCost,Func<bool> costAvailable)
    {
        this.balance=balance;this.costAvailable=costAvailable;Model=new(balance(),addButton,showCost);
        if(addButton){add=new(id,listener,Res.IMAGE_ADD_COIN_BUTTON_UNSELECTED,Res.IMAGE_ADD_COIN_BUTTON_SELECTED);AddWidget(add);}
        NativeUiWidget? geometry=add is null?null:new(()=>new(add.mX,add.mY,add.mWidth,add.mHeight),r=>add.Resize(r.X,r.Y,r.Width,r.Height),add.Move);
        layout=new(r=>Resize(r.X,r.Y,r.Width,r.Height),geometry,key=>new(Res.NativeImages[key].mWidth,Res.NativeImages[key].mHeight),costAvailable);
    }
    public void Layout(int state,int direction)=>Model.Layout(state,direction,layout);
    public void HideStoreButton(){storeAvailable=false;if(add is not null){add.SetVisible(false);add.SetDisabled(true);add.mMouseVisible=false;}}
    public void BeginSlide(int direction,float start,float end){SlideIn(direction,start,end);add?.SlideIn(direction,start,end);if(!storeAvailable)HideStoreButton();}
    public void BeginFade(float start,float end){FadeOut(start,end);add?.FadeOut(start,end);}
    public override void Update(){base.Update();Model.Update();}
    public override void Draw(Graphics g)=>Model.Draw(Motion.Opacity,new(BlitzBoardRenderer.Calls(g,_=>{}),
        _=>Res.FONT_TINY_TEXT.GetHeight(),costAvailable,balance,()=>storeAvailable&&add is {} b?new(b.mX,b.mY,b.mWidth,b.mHeight):default));
}
