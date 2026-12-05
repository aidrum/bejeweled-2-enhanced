namespace Sexy;

// Original LeaderboardWidget0x479a0, native slot8. This host binds its state0
// offline children; friend rows and online previews are outside this scope.
public sealed class OriginalBlitzLobbyWidget : OriginalInterfaceWidget,ButtonListener
{
    public NativeBlitzLobby Model {get;}=new();
    public Image CurrentBackdrop=>backdrops.Current(Screen.LayoutDirection==1);
    private readonly Dictionary<int,Widget> children=[];
    private readonly OriginalCoinBankWidget coins;
    private readonly OriginalBlitzMessagePlate message;
    private readonly OriginalBlitzConnectionBar connection;
    private readonly OriginalBlitzOfflineRow offline;
    private readonly OriginalWidgetSnapshot popup=new();
    private readonly OriginalBoardBackdrops backdrops;
    private readonly NativeBlitzLobbyLayoutCalls layout;
    private readonly NativeBlitzLobbyTransitionCalls transitions;
    private readonly NativeBlitzLobbyContentCalls content;
    private readonly NativeBlitzLobbyActionCalls actions;
    public OriginalBlitzLobbyWidget(OriginalInterfaceHost host,NativeBlitzLobbyActionCalls actions):base(host)
    {
        this.actions=actions;backdrops=new(app,true);
        Add(0x11c,new OriginalBitmapButton(0,this,Res.IMAGE_PLAY_UNSELECTED,Res.IMAGE_PLAY_SELECTED));
        Add(0x120,new OriginalBitmapButton(1,this,Res.IMAGE_BACK_BUTTON_UNSELECTED,Res.IMAGE_BACK_BUTTON_SELECTED));
        Add(0x124,new OriginalBitmapButton(2,this,Res.IMAGE_INFO_BUTTON_UNSELECTED,Res.IMAGE_INFO_BUTTON_SELECTED));
        Add(0x118,new Widget()); // Native preview remains invisible in state0.
        Add(0x100,new Widget());
        coins=new(9,this,app.BlitzAccount.AvailableCoins,true,false,()=>throw new NotSupportedException("Boost-selection cost query is not part of the offline lobby."));
        Add(0x128,coins);
        coins.HideStoreButton();
        connection=new(this,()=>app.BlitzAccount.State,()=>true,()=>app.BlitzAccount.Offline,true);Add(0x12c,connection,0x100);
        Add(0x10c,new Widget(),0x100);
        message=new();Add(0x104,message,0x10c);
        offline=new();Add(0x108,offline,0x10c);
        var friends=new ScrollWidget();Add(0x110,friends,0x10c);Add(0x114,new Widget(),0x110);
        // The account's state0 enumeration supplies its original local-user row.
        app.BlitzAccount.RebuildOfflineLeaderboard(avatar=>((Image)avatar).Dispose(),
            OriginalBlitzAvatar.Decode,()=>offline.Refresh(app.BlitzAccount));
        layout=new(Geometry,SetVisible,r=>Resize(r.X,r.Y,r.Width,r.Height),()=>backdrops.Load(Model.BackdropIndex),backdrops.Exchange,
            state=>Model.PrepareNotices(state,Query,message.ResetMessage,SelectNotice),(state,role,direction)=>coins.Layout(state,direction),
            r=>friends.SetScrollInsets(new(r.X,r.Y,r.Width,r.Height)),color=>friends.SetColor(0,new Microsoft.Xna.Framework.Color(color.R,color.G,color.B,color.A)),friends.EnableBackgroundFill,
            (id,p)=>friends.AddOverlayImage(Res.NativeImages[id],new(p.X,p.Y)),id=>new(Res.NativeImages[id].mWidth,Res.NativeImages[id].mHeight),
            _=>{},()=>app.BlitzAccount.LocalLeaderboardIndex,_=>new(0,0,320,64),(p,animated)=>friends.ScrollToPoint(new(p.X,p.Y),animated));
        transitions=new((id,d,s,e)=>((OriginalInterfaceButton)children[id]).SlideIn(d,s,e),
            (id,s,e)=>((OriginalInterfaceButton)children[id]).FadeOut(s,e),coins.BeginSlide,coins.BeginFade,popup.Dismiss,
            (id,v)=>children[id].SetVisible(v),()=>app.BlitzAccount.State,ChangeContent,SetTransitionDuration);
        content=new(()=>popup.mParent is not null,()=>popup.TransportBusy,popup.Dismiss,(id,v)=>children[id].SetVisible(v),SetDisabled,
            (_,_,_,_,_,_)=>throw new NotSupportedException("Online/preview two-widget transitions are separate native paths."),
            (id,d,s,e)=>popup.Show(children[id],d,s,e),(id,s,e)=>popup.Hide(children[id],s,e),SelectNotice,message.ResetMessage,()=>{});
    }
    private void Add(int id,Widget widget,int parent=0)
    {children.Add(id,widget);if(parent==0)AddWidget(widget);else children[parent].AddWidget(widget);}
    private NativeUiWidget Geometry(int id)
    {var w=children[id];return new(()=>new(w.mX,w.mY,w.mWidth,w.mHeight),r=>w.Resize(r.X,r.Y,r.Width,r.Height),w.Move);}
    private int Query(int slot)=>slot==0x40?0:app.BlitzAccount.Query(slot); // Retired SDK has no valid session.
    public void ResetMessage()=>message.ResetMessage();
    public void RefreshAccountRow()=>offline.Refresh(app.BlitzAccount);
    public void SetBalance(int balance,bool immediate)=>coins.Model.SetBalance(balance,immediate);
    public void SetBackdrop(int index)=>Model.BackdropIndex=index;
    public void SetRoundCoins(int coins)=>message.Model.RoundCoins=coins;
    private void SelectNotice(int index)=>Model.SelectNotice(index,flag=>
    {
        if(flag==4)ShowOfflineSummary(); // Replace retired Facebook prompt with native score format.
        else if(flag==1)ShowOfflineSummary();
        else if(flag==5)message.SetTip(true,"Unable to connect to the server.  Tap refresh to try again."); //0x2a8828.
        else throw new NotSupportedException($"Native message format{flag} requires its separate account state.");
    });
    private void ShowOfflineSummary()
    {
        var game=app.BlitzAccount.Cache.CurrentGame;
        bool completed=game?.LifeCycle==1;
        int score=completed?game!.Score:app.BlitzAccount.Cache.LocalUser?.LocalScore??0;
        int coins=completed?game!.Coins:0;
        // Original account0xba2e8 returns the actual medal ID;0xbaf28 maps
        // id-1 to the standard20 medal images, then the final20 image.
        long id=completed?game!.Medal?.Id??0:0;Image? medalImage=null;
        if(id>0){int index=id>20?20:(int)id-1;medalImage=Res.NativeImages[Res.AtlasEntries.Single(entry=>entry.Name=="IMAGE_LEADERBOARD_MEDAL_"+index).Global];}
        message.SetRoundSummary(score,coins,completed&&game!.NewHigh,medalImage);
    }
    private void ChangeContent(int next)=>Model.ChangeContent(next,Screen.LayoutDirection,content);
    protected override void SetupLayout(int state,uint role,int direction)
    {
        if(app.BlitzAccount.State!=0)throw new NotSupportedException("Only the original offline lobby path is enabled.");
        Model.Layout(state,role,Screen.Role,direction,app.mWidth,app.mHeight,layout);offline.Refresh(app.BlitzAccount);
        int bottom=app.Viewport.BottomOffset(app.mHeight);
        foreach(int id in new[]{0x120,0x124}){var button=children[id];button.Move(button.mX,button.mY+bottom);}
    }
    protected override void BeginEntrance(int state,uint role,int direction)
    {app.PlayBlitzLobbyMusic();Model.Enter(direction,transitions);}
    protected override void BeginExit(int state,uint role,int direction)=>Model.Exit(transitions);
    public override void Update()
    {
        base.Update();Model.Update(unchecked((int)Screen.Role),new(()=>popup.mParent is not null,()=>popup.Busy,popup.Dismiss,
            ()=>Screen.TransitionActive,SetDisabled,ChangeContent,()=>Model.Notices.Count,SelectNotice));
    }
    public override void Draw(Graphics g)=>Model.Draw(Screen.Role,Screen.Tick,Screen.TransitionStartTick,Screen.TransitionEndTick,
        BlitzBoardRenderer.Calls(g,_=>{}),()=>base.Draw(g),()=>app.Viewport.DrawBackground(g,backdrops.Current(Screen.LayoutDirection==1)));
    public void ButtonDepress(int id)
    {
        if(id==0&&!actions.InputDisabled())app.BeginBlitzSelection(()=>NativeBlitzLobby.Button(id,actions));
        else NativeBlitzLobby.Button(id,actions);
    }
    public void ButtonPress(int id)=>app.PlaySample(Res.SOUND_CLICK);
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}
    public void ButtonMouseEnter(int id){}
    public void ButtonMouseLeave(int id){}
    public void ButtonMouseMove(int id,int x,int y){}
    public override void Dispose(){popup.Dismiss();popup.Dispose();backdrops.Dispose();foreach(var child in children.Values)child.Dispose();base.Dispose();}
}
