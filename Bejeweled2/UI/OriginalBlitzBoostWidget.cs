using Microsoft.Xna.Framework;

namespace Sexy;

// Original BoostScreen0xe831c, slot20, with locally enabled account features.
public sealed class OriginalBlitzBoostWidget : OriginalInterfaceWidget,ButtonListener
{
    public NativeBlitzBoostScreen Model {get;}=new();
    private readonly Dictionary<int,Widget> children=[];
    private readonly OriginalCoinBankWidget coins;
    private readonly Selector selector;
    private readonly OriginalBlitzMessagePlate description;
    private readonly Unavailable message;
    private readonly Action startBoard;
    private readonly Action<int> accountButton;
    private readonly Func<Image> backdrop;
    private readonly NativeBlitzBoostLayoutCalls layout;
    private readonly NativeBlitzBoostMotionCalls motion;
    public OriginalBlitzBoostWidget(OriginalInterfaceHost host,Action startBoard,Action<int> accountButton,Func<Image> backdrop):base(host)
    {
        this.startBoard=startBoard;this.accountButton=accountButton;this.backdrop=backdrop;
        Add(0xa8,new OriginalBitmapButton(9,this,Res.IMAGE_PLAY_UNSELECTED,Res.IMAGE_PLAY_SELECTED));
        Add(0xac,new OriginalBitmapButton(10,this,Res.IMAGE_BACK_BUTTON_UNSELECTED,Res.IMAGE_BACK_BUTTON_SELECTED));
        Add(0xb0,new OriginalBitmapButton(11,this,Res.IMAGE_INFO_BUTTON_UNSELECTED,Res.IMAGE_INFO_BUTTON_SELECTED));
        coins=new(12,this,app.BlitzAccount.AvailableCoins,true,true,app.BlitzAccount.BoostSlotsAvailable);Add(0xb4,coins);
        coins.HideStoreButton();
        selector=new(this,app);Add(0xb8,selector);
        description=new(0x2f6044);Add(0xbc,description);
        message=new();Add(0xc0,message);message.SetVisible(false);
        layout=new(SetVisible,(w,h)=>Resize(0,0,w,h),Geometry,selector.Layout,coins.Layout);
        motion=new(Slide,Fade,SetTransitionDuration,SetDescription,description.ClearMessage,message.SetVisible);
    }
    private void Add(int id,Widget child){children.Add(id,child);AddWidget(child);}
    private NativeUiWidget Geometry(int id){var w=children[id];return new(()=>new(w.mX,w.mY,w.mWidth,w.mHeight),r=>w.Resize(r.X,r.Y,r.Width,r.Height),w.Move);}
    private void SetDescription(int index)=>description.SetTip(NativeAtlasImageIds.Global(0x27e2+index),NativeBlitzBoostScreen.Descriptions[index]);
    private void Slide(int id,int d,float s,float e)
    {
        switch(children[id])
        {
            case OriginalInterfaceButton b:b.SlideIn(d,s,e);break;
            case OriginalCoinBankWidget b:b.BeginSlide(d,s,e);break;
            case Selector b:b.BeginSlide(d,s,e);break;
            case OriginalInterfaceControl b:b.SlideIn(d,s,e);break;
        }
    }
    private void Fade(int id,float s,float e)
    {
        switch(children[id])
        {
            case OriginalInterfaceButton b:b.FadeOut(s,e);break;
            case OriginalCoinBankWidget b:b.BeginFade(s,e);break;
            case Selector b:b.BeginFade(s,e);break;
            case OriginalInterfaceControl b:b.FadeOut(s,e);break;
        }
    }
    protected override void SetupLayout(int state,uint role,int direction)
    {
        NativeBlitzBoostScreen.Layout(state,unchecked((int)role),direction,app.mWidth,app.mHeight,layout);
        int bottom=app.Viewport.BottomOffset(app.mHeight);
        foreach(int id in new[]{0xac,0xb0}){var button=children[id];button.Move(button.mX,button.mY+bottom);}
    }
    protected override void BeginEntrance(int state,uint role,int direction)
    {
        app.BlitzFeatures.PrepareSelection(app.Profile.BoostAutoRenew);
        selector.Selection.Refresh(app.BlitzFeatures.Charges,app.BlitzAccount.BoostRecharge,app.Profile.BoostAutoRenew,app.BlitzFeatures.TakeRenew);
        coins.Model.SetCost(app.BlitzFeatures.SelectionCost(SelectedIds()));Model.Enter(direction,motion);
    }
    private IEnumerable<int> SelectedIds()=>selector.Selection.Slots.Where(s=>s.Id>=0&&s.Target>0).Select(s=>s.Id);
    protected override void BeginExit(int state,uint role,int direction)=>Model.Exit(motion);
    public override void CompleteUiTransition(int state)
    {
        base.CompleteUiTransition(state);if(Screen.Role!=1)return;
        // Register+18 -> bb664 synchronously supplies current account state.
        // Register+20 -> bb994 then supplies boosts flag/message/balance. For
        // original state0, be188 chooses UTF32 message2ad35c (invalid session).
        Model.AccountState=4;Model.BoostsEnabled=app.BlitzAccount.BoostsEnabled;
        if(!Model.BoostsEnabled){message.BeginFadeIn(0,.4f);message.SetMessage(NativeBlitzBoostScreen.OfflineMessage);}
        coins.Model.SetBalance(app.BlitzAccount.AvailableCoins(),false);
    }
    public override void Update(){base.Update();Model.Update(SetDescription,i=>selector.Highlight=i,_=>throw new NotSupportedException("Connecting-state message requires the native account path."));}
    public override void Draw(Graphics g)=>Model.Draw(Screen.Role,unchecked(Screen.Tick-Screen.TransitionStartTick),BlitzBoardRenderer.Calls(g,_=>{}),()=>base.Draw(g),_=>app.Viewport.DrawBackground(g,backdrop()));
    public void ButtonDepress(int id)
    {
        if(mDisabled)return;
        if(id is >=0 and <5||id is >=6 and <9)
        {
            int index=id<5?id:selector.Selection.Slots[id-6].Id;if(index<0)return;
            Model.DescriptionIndex=index;Model.DescriptionCountdown=500;selector.Highlight=index;SetDescription(index);
            bool before=selector.Selection.Cards[index].Target>0;
            // Owned inventory stays selected until used up. Reservations can
            // be cancelled without spending or refunding any coins.
            if(before&&app.BlitzFeatures.Charges(index)>0){app.PlaySample(Res.SOUND_BOOST_BAD_CLICK);return;}
            if(selector.Selection.Toggle(index))
            {coins.Model.AddCost(before?-app.BlitzAccount.BoostPrice(index):app.BlitzAccount.BoostPrice(index));app.PlaySample(before?Res.SOUND_BOOST_SOLD:Res.SOUND_BOOST_BOUGHT);}
            else app.PlaySample(Res.SOUND_BOOST_BAD_CLICK);
            return;
        }
        // Native0xea33c checks the complete reservation before BuyBoost calls.
        if(id==9)
        {
            if(!app.BlitzFeatures.PurchaseSelection(SelectedIds()))
            {app.ShowBoardAlert(new(43,"Not enough Coins.",1002,"OK"));return;}
            app.SaveProfile();coins.Model.SetBalance(app.BlitzAccount.AvailableCoins(),true);coins.Model.SetCost(0);startBoard();
        }
        else if(id==10)app.SetUiState(18);
        else if(id==11)app.SetUiState(33);
        else if(id==12)accountButton(9);
    }
    public void ButtonPress(int id){if(id>=9)app.PlaySample(Res.SOUND_CLICK);} //0xe7bf8.
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}
    public void ButtonMouseEnter(int id){}
    public void ButtonMouseLeave(int id){}
    public void ButtonMouseMove(int id,int x,int y){}
    public override void Dispose(){foreach(var child in children.Values)child.Dispose();base.Dispose();}

    // Selector ctor0xfb0e8/layout0xf9558/Draw0xf98ec, with its five uncharged
    // cards, three empty selected slots and original FancyText heading.
    private sealed class Selector : OriginalInterfaceControl
    {
        private readonly OriginalInterfaceButton[] cards=new OriginalInterfaceButton[5],slots=new OriginalInterfaceButton[3];
        private readonly OriginalFancyTextWidget title;
        private readonly Bejeweled2App app;
        public int Highlight;
        public NativeBlitzBoostSelection Selection {get;}=new();
        public Selector(ButtonListener listener,Bejeweled2App app)
        {
            this.app=app;mClip=false;
            for(int i=0;i<5;i++){cards[i]=new Card(i,listener,Selection,app.BlitzAccount);cards[i].Resize(0,0,Res.IMAGE_BOOST_BUTTON_BACKPLATE.mWidth,Res.IMAGE_BOOST_BUTTON_BACKPLATE.mHeight+Res.FONT_TINY_TEXT.GetLineSpacing());AddWidget(cards[i]);}
            for(int i=0;i<3;i++){slots[i]=new SelectedSlot(i+6,listener,Selection,app.BlitzAccount);slots[i].Resize(0,0,Res.IMAGE_GEM_DETONATE_FULL.mWidth,Res.IMAGE_GEM_DETONATE_FULL.mHeight+Res.FONT_TINY_TEXT.GetLineSpacing());AddWidget(slots[i]);}
            title=new(Res.FONT_BIG_TEXT);title.Resize(0,0,320,Res.FONT_BIG_TEXT.GetLineSpacing());
            var text=new NativeFancyText{Width=title.mWidth,Height=title.mHeight};text.Clear();text.Font=OriginalFancyTextWidget.Metrics(0,Res.FONT_BIG_TEXT);
            text.Alignment=0;text.Color=new(255,255,0,255);text.AddWrappedText("CHOOSE YOUR BOOSTS",0);text.NewLine(0);text.ComposeFinish(1);title.Composition=text;AddWidget(title);
        }
        public void Layout(int state,int direction)
        {
            Resize(0,0,320,320);for(int i=0;i<5;i++)cards[i].Move(17+60*i,166);for(int i=0;i<3;i++)slots[i].Move(71+63*i,61);
        }
        public void BeginSlide(int d,float s,float e){SlideIn(d,s,e);foreach(var b in slots)b.FadeIn(s,e);foreach(var b in cards)b.FadeIn(s,e);title.SlideIn(d,s,e);}
        public void BeginFade(float s,float e){FadeOut(s,e);title.FadeOut(s,e);foreach(var b in cards)b.FadeOut(s,e);foreach(var b in slots)b.FadeOut(s,e);}
        public override void Update(){base.Update();Selection.Update();}
        public override void Draw(Graphics g)
        {
            int top=Math.Min(0,app.DisplayRect.mY-(int)GetAbsPos().mY);
            g.SetColorizeImages(true);g.SetColor(new Color(0,0,0,(int)(Motion.Opacity*148f)));g.FillRect(0,top,mWidth,mHeight-top);
            g.SetColor(new Color(255,255,255,(int)(Motion.Opacity*255f)));g.DrawImage(Res.IMAGE_BOOST_SCREEN_BACKPLATE,0,23);
            g.DrawImage(Res.IMAGE_HIGHLIGHT_ARROW,cards[Highlight].mX+12,235);g.SetColorizeImages(false);
        }
    }
    private sealed class Card(int id,ButtonListener listener,NativeBlitzBoostSelection selection,NativeBlitzAccount account):OriginalInterfaceButton(id,listener)
    {public override void Draw(Graphics g)=>NativeBlitzBoostScreen.DrawCard(mId,selection.Cards[mId].Current,account.BoostPrice(mId),Motion.Opacity,IsButtonDown(),selection.Count<3||selection.Cards[mId].Target>0,BlitzBoardRenderer.Calls(g,_=>{}));}
    private sealed class SelectedSlot(int id,ButtonListener listener,NativeBlitzBoostSelection selection,NativeBlitzAccount account):OriginalInterfaceButton(id,listener)
    {public override void Draw(Graphics g){var slot=selection.Slots[mId-6];NativeBlitzBoostScreen.DrawCard(slot.Id,slot.Current,account.BoostPrice(slot.Id),Motion.Opacity,IsButtonDown(),true,BlitzBoardRenderer.Calls(g,_=>{}),true);}}

    // Error overlay ctor0xed40c, own Update0xed0a8, Draw0xed0e0, compose0xed16c.
    private sealed class Unavailable : OriginalInterfaceControl
    {
        private readonly OriginalFancyTextWidget text;
        public Unavailable(){Resize(0,0,Res.IMAGE_ERROR_OVERLAY_BOX.mWidth,Res.IMAGE_ERROR_OVERLAY_BOX.mHeight);text=new(Res.FONT_TINY_TEXT);AddWidget(text);}
        public void BeginFadeIn(float s,float e){FadeIn(s,e);text.FadeIn(s,e);}
        public void SetMessage(string value)
        {
            // Insets(56,56,52,58), initializer0xaaa0 -> BSS0x33dd80.
            text.Resize(56,56,mWidth-52-56,mHeight-58-56);
            var composition=new NativeFancyText{Width=text.mWidth,Height=text.mHeight};composition.Clear();composition.Font=OriginalFancyTextWidget.Metrics(0,Res.FONT_TINY_TEXT);
            composition.Color=new(255,255,255,255);composition.Alignment=0;composition.AddWrappedText(value,0);composition.NewLine(0);composition.ComposeFinish(2);text.Composition=composition;
        }
        public override void Update(){base.Update();if(!(Motion.Opacity>0))SetVisible(false);}
        public override void Draw(Graphics g){if(!mVisible)return;g.SetColorizeImages(true);g.SetColor(new Color(255,255,255,(int)(Motion.Opacity*255f)));g.DrawImage(Res.IMAGE_ERROR_OVERLAY_BOX,0,0);g.SetColorizeImages(false);}
    }
}
