namespace Sexy;

public sealed record NativeBlitzLobbyLayoutCalls(Func<int,NativeUiWidget> Child,
    Action<bool> Visible,Action<NativeSourceRect> Resize,Action RegisterRefresh,
    Action RefreshAssets,Action<int> PrepareState,Action<int,int,int> CoinLayout,
    Action<NativeSourceRect> ListInsets,Action<NativeColor> ListColor,Action<bool> ListOption,
    Action<uint,NativePoint> ListImage,Func<uint,NativePoint> ImageSize,Action<int> RefreshRows,
    Func<int> LocalPlayerIndex,Func<int,NativeSourceRect> PlayerRow,Action<NativePoint,bool> Scroll);
public sealed record NativeBlitzLobbyTransitionCalls(Action<int,int,float,float> Slide,
    Action<int,float,float> Fade,Action<int,float,float> CoinSlide,Action<float,float> CoinFade,
    Action DismissPopup,Action<int,bool> ChildVisible,Func<int> AccountState,Action<int> Content,
    Action<float> Duration);
public sealed record NativeBlitzLobbyActionCalls(Func<bool> InputDisabled,Func<bool> BoostsEnabled,
    Action ResetMessage,Action<MobileGameMode> Mode,Action OpenBoardOrResume,Action<int> State,Action<int> OtherButton);
public sealed record NativeBlitzLobbyContentCalls(Func<bool> HasPopup,Func<bool> PopupTransportBusy,
    Action DismissPopup,Action<int,bool> ChildVisible,Action<bool> Disabled,
    Action<int,int,int,int,float,float> Switch,Action<int,int,float,float> Show,Action<int,float,float> Hide,
    Action<int> Notice,Action ResetMessage,Action RefreshList);
public sealed record NativeBlitzLobbyUpdateCalls(Func<bool> HasPopup,Func<bool> PopupBusy,Action DismissPopup,
    Func<bool> TransitionActive,Action<bool> Disabled,Action<int> Content,Func<int> NoticeCount,Action<int> Notice);

// Original LeaderboardWidget ctor0x479a0's own scalar/curve state and its
// layout/entrance/exit/offline Play/Back/Options bodies. Child ownership,
// popup transport, asset registration and account notifications are separate
// native services; this does not replace the lobby with a custom mode menu.
public sealed class NativeBlitzLobby
{
    public bool RefreshAssetsNeeded=true; // +0x15d.
    public int BackdropIndex=12; // +0xa8, ctor0x479a0; board writes before its loader.
    public int WantedContent,Content,PreviousContent,NoticeIndex,NoticeTicks; // +ac/b0/b4/13c/140.
    public readonly List<int> Notices=[]; // +130 vector.
    public readonly NativeKeyInterpolator<float> Fader=NativeKeyInterpolators.Float(); // +b8.

    // Complete SetupForState0x49294. Widget+0xbc is Move here, not the
    // PodButton CenterAt helper used by the separate main-menu layout.
    public void Layout(int state,uint role,uint oldRole,int direction,int width,int height,NativeBlitzLobbyLayoutCalls c)
    {
        c.Visible(true);
        if(RefreshAssetsNeeded){c.RegisterRefresh();c.RefreshAssets();RefreshAssetsNeeded=false;}
        c.Resize(new(0,0,width,height));
        if(oldRole==0&&role!=0)c.PrepareState(state);
        bool portrait=direction==0;
        c.Child(0x11c).Move(portrait?85:323,portrait?385:170);
        c.Child(0x120).Move(portrait?0:320,portrait?436:277);
        c.Child(0x124).Move(portrait?260:420,portrait?436:277);
        int headerHeight=c.Child(0x12c).Rect.Height,extraHeight=c.Child(0x128).Rect.Height;
        var content=new NativeSourceRect(0,0,320,unchecked(headerHeight+extraHeight+291));
        c.Child(0x100).Resize(content);c.Child(0x12c).Move(0,291);
        // ARM stack slot+0x44 is overwritten with291 before the body Resize;
        // the outer content retains the status/coin heights, the body does not.
        c.CoinLayout(state,unchecked((int)role),direction);var body=content with{Height=291};c.Child(0x10c).Resize(body);
        c.Child(0x104).Move(content.X,content.Y);
        var message=c.Child(0x104).Rect;
        int top=unchecked(message.Y+message.Height);
        var list=new NativeSourceRect(0,top,320,unchecked(body.Height+body.Y-top));
        c.Child(0x108).Resize(list);c.Child(0x110).Resize(list);
        c.ListInsets(new(2,2,4,2));c.ListColor(new(0,0,0,0xa7));c.ListOption(true);
        c.ListImage(0x2f5ef4,new(0,0)); // Native literals0x49650/+0x49510.
        uint bottom=0x2f5efc;var size=c.ImageSize(bottom);c.ListImage(bottom,new(0,unchecked(list.Height-size.Y)));
        c.Child(0x118).Move(portrait?4:6,4);c.RefreshRows(-1);
        int index=c.LocalPlayerIndex();
        if(index>=0)
        {
            var row=c.PlayerRow(Math.Max(unchecked(index-1),0));
            // Original literal0x4964c is0.1f; other ranks use0.75f. Stack
            // slot+0x74 is the returned rectangle's height, not its width.
            float weight=index==0?.1f:.75f;
            int y=unchecked(row.Y+(int)(weight*(float)row.Height));
            c.Scroll(new(row.X,y),false);
        }
    }
    // Complete entrance0x49c64; account state0 selects original offline child.
    public void Enter(int direction,NativeBlitzLobbyTransitionCalls c)
    {
        if(direction==0)
        {
            // Original portrait slide literal0x49e18 is0.4f.
            c.Slide(0x11c,3,0,.4f);c.Slide(0x120,1,0,.4f);c.Slide(0x124,0,0,.4f);c.CoinSlide(2,0,.5f);
        }
        else
        {
            c.Slide(0x11c,0,0,.5f);c.Slide(0x120,3,0,.5f);c.Slide(0x124,3,0,.5f);c.CoinSlide(0,0,.5f);
        }
        WantedContent=0;Content=0;PreviousContent=0;c.DismissPopup();
        c.ChildVisible(0x118,false);c.ChildVisible(0x108,false);c.ChildVisible(0x10c,false);
        c.Content(c.AccountState()==0?1:2);
        Fader.SetKey(0,0,false,true);Fader.SetKey(50,1,false,true);c.Duration(.6f); //0x49e1c.
    }
    // Complete exit0x49b9c. It retains fader keys outside the replaced ticks.
    public void Exit(NativeBlitzLobbyTransitionCalls c)
    {
        c.Fade(0x11c,0,.5f);c.Fade(0x120,0,.5f);c.Fade(0x124,0,.5f);c.CoinFade(0,.5f);c.Content(0);
        Fader.SetKey(0,1,false,true);Fader.SetKey(50,0,false,true);c.Duration(.5f);
        RefreshAssetsNeeded=true;NoticeTicks=0;
    }
    // Complete own Draw0x46ed4. It paints the shared app backdrop before the
    // framework traverses children, using clamped transition ticks0x461ec.
    public void Draw(uint role,int tick,int start,int end,BlitzBoardDrawCalls c,Action baseDraw,Action background)
    {
        c.Colorize(true);baseDraw();
        if(role!=0)
        {
            int elapsed=Math.Max(unchecked(Math.Min(tick,end)-start),0);
            int alpha=Fader.Empty?255:unchecked((int)(Fader.Tick((float)elapsed)*255f));
            c.Color(new(255,255,255,alpha));background();
        }
        c.Colorize(false);
    }
    // Complete content transport0x4965c. Popup functions0x608ac/0x60748/
    //0x60658 own child movement, while this method owns the native phase state.
    public void ChangeContent(int next,int direction,NativeBlitzLobbyContentCalls c)
    {
        WantedContent=next;if(Content==next)return;
        if(c.HasPopup())
        {
            if(c.PopupTransportBusy())return;
            WantedContent=PreviousContent;Content=PreviousContent;
            c.DismissPopup();c.ChildVisible(0x118,PreviousContent==3);
            c.ChildVisible(0x108,PreviousContent==1);c.ChildVisible(0x10c,PreviousContent==2);
        }
        c.Disabled(true);int old=Content;Content=next;PreviousContent=old;
        if(unchecked((uint)(next-1))<2)
        {
            if(old==1){c.Switch(0x108,0x110,1,direction==0?2:1,0,.5f);return;}
            if(old==2){c.Switch(0x110,0x108,3,direction==0?3:0,0,.5f);return;}
            c.ChildVisible(0x110,next==2);c.ChildVisible(0x108,next!=2);
            if(PreviousContent!=3)
            {
                if(PreviousContent!=0)return;
                c.ChildVisible(0x10c,true);c.Show(0x100,2,0,.5f);c.RefreshList();return;
            }
            c.Notice(0);c.ChildVisible(0x10c,true);c.ChildVisible(0x104,true);
            c.Switch(0x118,0x100,4,0,0,.5f);return;
        }
        if(next==3){c.ResetMessage();c.Switch(0x100,0x118,4,0,0,.5f);}
        else if(next==0)c.Hide(old==3?0x118:0x100,0,.5f);
    }
    // Own Update0x49ad0 follows shared InterfaceWidget::Update. In the ARM
    // pending-content call0x49b68, r1 is WantedContent loaded at0x49b54.
    public void Update(int role,NativeBlitzLobbyUpdateCalls c)
    {
        if(c.HasPopup()&&!c.PopupBusy())
        {
            c.DismissPopup();
            if(WantedContent!=Content)c.Content(WantedContent);
            else if(role>0&&!c.TransitionActive())c.Disabled(false);
        }
        if(NoticeTicks==0)return;
        NoticeTicks=unchecked(NoticeTicks-1);if(NoticeTicks!=0)return;
        int index=unchecked(NoticeIndex+1);if(index==c.NoticeCount())index=0;c.Notice(index);
    }
    // Complete notice rotation selection0x48fb0; bridge query+0x40 is the
    // actual session-valid platform service, independent of its state+8.
    public void PrepareNotices(int state,Func<int,int> query,Action resetMessage,Action<int> notice)
    {
        int lastScore=query(0x9c),start=query(0x74);resetMessage();Notices.Clear();
        if(query(0x40)==0)Notices.Add(4);
        else if(query(0x54)!=0)Notices.Add(6);
        else if(query(0x50)!=0)Notices.Add(5);
        else
        {
            if(lastScore!=0&&state==19)Notices.Add(1);else if(start!=0)Notices.Add(3);
            if(query(0xc0)!=0)Notices.Add(2);
        }
        if(Notices.Count==0)Notices.Add(0);notice(0);
    }
    // Own state of SelectNotice0x48994; original message formatting remains
    // a presentation service selected by the actual flag, not a new message.
    public void SelectNotice(int index,Action<int> present)
    {
        if(Content is 3 or 1)return;NoticeIndex=index;present(Notices[index]);
        if(Notices.Count>1)NoticeTicks=700;
    }
    // Actual offline controls in ButtonDepress0x4ab2c (listener thunk0x4ab24).
    public static void Button(int id,NativeBlitzLobbyActionCalls c)
    {
        if(c.InputDisabled())return;
        if(id==0)
        {
            c.ResetMessage();
            if(!c.BoostsEnabled()){c.Mode(MobileGameMode.Blitz);c.OpenBoardOrResume();}
            else c.State(32);
        }
        else if(id==1)c.State(2);
        else if(id==2)c.State(29);
        else c.OtherButton(id);
    }

    // Reachable state0 branches of0x4ab2c. The native dialogs use cancel-
    // position button1003 "OK"; dismissing it makes no account request.
    // These predicates are separate original getters, +0x40 and +0x44.
    public static NativeBlitzLobbyDialog? OfflineAccountButton(int id,bool sessionValid,bool hasSession)
    {
        if(id==9&&!sessionValid)return new(36,"Please log in to Facebook to access the Coin Store.",1003,"OK"); //2a912c.
        if(id==1004&&!hasSession)return new(35,
            "A network connection is not available.  A connection is required to log in to Facebook and share scores with friends on the leaderboard.",1003,"OK"); //2a8e48.
        return null;
    }
}

public sealed record NativeBlitzLobbyDialog(int Id,string Message,int CancelId,string CancelLabel);
