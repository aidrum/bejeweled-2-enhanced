using Microsoft.Xna.Framework;

namespace Sexy;

// CBoardBej3's platform/widget binding. The original constructor, outer update,
// gameplay, input and rendering execute in Core; native children retain their
// construction/traversal positions rather than being folded into UpdateGame.
public sealed class OriginalBlitzBoardScreen : OriginalInterfaceWidget,ButtonListener
{
    public CBoardBej3State Board {get;private set;}=null!;
    public CBoardBej3Session Session {get;private set;}=null!;
    private OriginalBitmapButton hint=null!,menu=null!;
    private OriginalLabelWidget timer=null!;
    private readonly OriginalBoardBackdrops backdrops;
    private readonly OriginalBlitzBoardOverlay overlay;
    private readonly OriginalBlitzLobbyWidget lobby;
    private readonly BlitzEffectsManagerState effects=new();
    private readonly BlitzBoardRenderer renderer;
    private readonly BlitzDoUpdateCalls ui;
    private readonly List<Widget> owned=[];
    private bool disposed;
    public Image CurrentBackdrop=>backdrops.Current(app.mWidth>app.mHeight);
    private NativePoint AppSize()=>new(app.mWidth,app.mHeight);
    private OriginalInterfaceButton Control(string name)=>name=="first"?menu:hint;
    internal static Font NativeFont(uint key)=>Res.MobileFont(Res.MainResourceGlobals.First(entry=>entry.Address==key).Name);
    public OriginalBlitzBoardScreen(OriginalInterfaceHost host,OriginalBlitzBoardOverlay overlay,OriginalBlitzLobbyWidget lobby,
        NativeProcessClock clock,NativeBlitzAccountCalls account,BlitzExplosionState explosions,BlitzHudProcessState hud):base(host)
    {
        this.overlay=overlay;this.lobby=lobby;backdrops=new(app,true);renderer=new(hud);mClip=false;mHasAlpha=true;mPriority=20;
        Board=CBoardBej3State.CreateNativeBoard(new(b=>
            {
                Board=b;b.Int(0x20,0);b.Int(0x7c,0);b.Int(0x80,0);b.Int(0x84,0);b.Int(0x88,0);b.Int(0x8c,0);
                b.Byte(0x48,1);b.Byte(0x49,1);b.Byte(0x4a,0);b.Byte(0x90,0);
                b.Rare=app.CreateRareRound();
            },clock.Milliseconds,app.BlitzAccount.RoundCalls(account),AppSize,()=>app.mUpdateCount,lobby,
            widget=>widget is OriginalBlitzLobbyWidget?widget:null,CreateChild,
            (child,r)=>((Widget)child).Resize(r.X,r.Y,r.Width,r.Height),child=>{var w=(Widget)child;owned.Add(w);AddWidget(w);},
            (child,insets,justification,lineJustification)=>
            {var label=(OriginalLabelWidget)child;label.ContentInsets=new(insets.X,insets.Y,insets.Width,insets.Height);label.Justification=justification;label.LineJustification=lineJustification;},
            BlitzProcessState.Process.Flags,PlaySound));
        Board.BackdropCount=backdrops.SelectedCount;
        var services=new BlitzSessionServices
        {
            AppSize=AppSize,BlitzFlags=()=>BlitzProcessState.Process.Flags,PieceOrder=Board.Pieces.AllocationOrder,
            CheatsEnabled=()=>false,WantsMoveHint=()=>app.TutorialNeeded(6),SetHintOpacity=value=>hint.Motion.Opacity=value,
            SetHintDisabled=hint.SetDisabled,
            Bar=new(key=>{if(key!=0x2f632c)throw new InvalidOperationException("Unexpected native timer font.");},
                color=>timer.SetColor(0,new Color(color.R,color.G,color.B,color.A)),text=>timer.Text=text,hint.SetDisabled,new(255,255,255,255)),
            SetEffectsAlpha=value=>effects.Storage.Float(0xbc,value),AddEffect=effects.AddNative,MarkDirty=MarkDirty,
            GemImageFrameCount=id=>{var image=Res.NativeImages[NativeAtlasImageIds.Global(id)];return image.mNumRows*image.mNumCols;},
            PlaySample=PlaySound,PlayPanned=PlayPanned,DestroyPieceChild=(_,offset)=>throw new NotSupportedException($"Owned native piece child{offset:x} has no host binding."),
            // Original ColorCycle palette initializer0x98dc ->0x33d258.
            DefaultPointColors=[new(255,0,0),new(255,255,0),new(0,255,0),new(0,255,255),new(0,0,255),new(255,0,255)],
            PreparePointFont=(point,key,text)=>{_ = NativeFont(key).StringWidth(text);},Pow=Math.Pow,Atan2=Math.Atan2,Cos=Math.Cos,Sin=Math.Sin,
            CoinImageHeight=()=>Res.IMAGE_MULTIPLIER2X.mHeight,GaugeImageWidth=()=>Res.IMAGE_MULTIPLIER1X.mWidth,
            StretchText=(text,duration)=>overlay.Announcement.Show(new(text,duration)),AvailableCoins=app.BlitzAccount.AvailableCoins,
            Submit=submission=>app.SubmitBlitzRound(submission,account),UpdateCoinWidget=lobby.SetRoundCoins,
            CatseyeProcess=app.CatseyeProcess,PhoenixProcess=app.PhoenixProcess,
            MovingText=overlay.ShowMovingText,
            ShowGameOver=_=>app.CompleteBlitzRound(),White=new(255,255,255,255)
        };
        Session=new(Board,Board.Random!,NativeRandomSources.Process.Global,services,explosions);
        ui=new()
        {
            AppSize=AppSize,HasTransitionOverlay=()=>false,ResizeTransitionOverlay=_=>throw new InvalidOperationException("No native transition-overlay child is attached."),
            MarkDirty=MarkDirty,PlaySample=PlaySound,StretchText=services.StretchText,
            HasDialog=_=>false, // Native GetDialog map excludes the custom Dialogoid/action sheet widgets.
            MousePosition=()=>mWidgetManager is null?null:new(mWidgetManager.mLastMouseX,mWidgetManager.mLastMouseY),
            MouseDrag=Session.MouseDrag,TrySwap=(piece,row,col,force,player)=>Session.TrySwap(piece,row,col,force,player),
            UpdateInterface=()=>{Board.UpdateInterfaceNative(()=>host.State.FinishTransition(host.Calls));Screen.Tick=Board.Tick;},
            HasLeaderboardWidget=()=>Board.LeaderboardWidget is not null,SetLeaderboardBackdrop=lobby.SetBackdrop,
            PrepareBackdrops=()=>backdrops.Load(Board.Int(0x13c)),ProcessBackdrops=backdrops.Exchange,UpdateGame=Session.UpdateGame
        };
    }
    private object CreateChild(BlitzChildConstruction request)
    {
        switch(request.Constructor)
        {
            case 0xac864:
                Board.PointsManager.ConstructNative(manager=>InitializeWidget(manager.Storage));return new PointsWidget(this);
            case 0x588a4:
                var button=new OriginalBitmapButton(request.Id,this,Res.NativeImages[request.Image],Res.NativeImages[request.SelectedImage],request.Text,Res.FONT_BUTTON);
                if(request.Id==1)hint=button;else menu=button;return button;
            case 0x45cf0:timer=new(request.Text,NativeFont(request.Font)){mMouseVisible=false};return timer;
            case 0x198468:return new OverlayProxy(this);
            case 0xaed2c:effects.ConstructNative(Board,manager=>InitializeWidget(manager.Storage));return new EffectsWidget(this);
            default:throw new NotSupportedException($"Native Blitz constructor{request.Constructor:x} is not bound.");
        }
    }
    private static void InitializeWidget(CEffectState raw)
    {
        raw.Int(0x20,0);raw.Int(0x24,0);raw.Int(0x28,0);raw.Int(0x2c,0);raw.Int(0x30,0);
        raw.Byte(0x48,1);raw.Byte(0x49,1);raw.Byte(0x4a,0);
    }
    private void PlaySound(uint key)=>app.PlaySample(Res.Sound(Res.MainResourceGlobals.First(entry=>entry.Address==key).Name));
    private void PlayPanned(BlitzMatchSound sound)
    {
        // The original family IDs are consecutive. Resolve each original
        // family member before using this host's independently allocated ID.
        uint key=unchecked(sound.BaseGlobal+(uint)sound.Offset*4u);
        app.PlaySample(Res.Sound(Res.MainResourceGlobals.First(entry=>entry.Address==key).Name),sound.Pan);
    }
    protected override void SetupLayout(int state,uint role,int direction)
    {
        NativeUiWidget Geometry(Widget w)=>new(()=>new(w.mX,w.mY,w.mWidth,w.mHeight),r=>w.Resize(r.X,r.Y,r.Width,r.Height),w.Move);
        Board.LayoutInterface(app.mWidth,app.mHeight,direction,Res.IMAGE_BAR_HORZ.mHeight,Res.IMAGE_BAR_VERT.mWidth,
            new(SetVisible,r=>Resize(r.X,r.Y,r.Width,r.Height),Geometry(menu),Geometry(hint),Geometry(timer),()=>timer.mVisible,
                name=>(name=="menu"?menu:hint).ResetTransition()));
        if(direction==0)
        {
            int bottom=app.Viewport.BottomOffset(app.mHeight);
            foreach(var button in new[]{menu,hint})button.Move(button.mX,button.mY+bottom);
        }
    }
    protected override void BeginEntrance(int state,uint role,int direction)
    {
        SetVisible(false);
        // f788 tests the board's preceding UiState (set by OpenBoard before
        // app.SetState20), then starts overlay0x1d630 with the capture flag.
        overlay.StartIntro(NativeBoardIntro.RetainsBackground(Screen.UiState));
    }
    protected override void BeginExit(int state,uint role,int direction)=>SetVisible(false); //0xf760.
    public void BeginInterface()
    {
        Board.BeginInterfaceTransition(Screen.LayoutDirection,timer.mVisible,new(name=>Control(name).ResetTransition(),
            (name,d,s,e)=>Control(name).SlideIn(d,s,e),name=>Control(name).Update(),timer.FadeIn,
            (_,_,_,_)=>throw new InvalidOperationException("No native backdrop child is attached."),()=>{},SetVisible));
    }
    private void EndInterface()=>Board.EndInterfaceTransition(timer.mVisible,(name,s,e)=>{if(name=="auxiliary")timer.FadeOut(s,e);else Control(name).FadeOut(s,e);});
    public override void SetUiState(int state,uint role,int direction)
    {
        if(role==1&&Screen.Role==uint.MaxValue){BeginInterface();Session.Unpause(true);}
        else if(Screen.Role==1&&role==uint.MaxValue){EndInterface();Session.Pause(true,false);}
        base.SetUiState(state,role,direction);Board.Int(0x7c,Screen.UiState);Board.Int(0x80,unchecked((int)Screen.Role));Board.Int(0x84,direction);Board.Byte(0x90,Screen.TransitionActive?(byte)1:(byte)0);
    }
    public override void CompleteUiTransition(int state){base.CompleteUiTransition(state);Board.Byte(0x90,0);}
    public override void InterfaceOrientationChanged(UI_ORIENTATION orientation)
    {
        base.InterfaceOrientationChanged(orientation);
        Board.Int(0x84,Screen.LayoutDirection); // Same native InterfaceWidget field.
    }
    public override void SetDisabled(bool disabled){base.SetDisabled(disabled);if(Board is {} b)b.Byte(0x4a,disabled?(byte)1:(byte)0);}
    public override void SetVisible(bool visible){base.SetVisible(visible);if(Board is {} b)b.Byte(0x48,visible?(byte)1:(byte)0);}
    public override void Update(){UpdateFrameworkWidget();UpdateSession();MarkDirty();}
    public void UpdateSession()
    {
        int tick=Board.Tick;Session.Update(BlitzProcessState.Process,app.Profile,ui);
        app.BlitzStarGems.Update(Board,Board.Byte(0x1078)==0?Math.Clamp(unchecked(Board.Tick-tick),0,32):0);
        app.UpdateBlitzMusic();
    }
    public override void Draw(Graphics g)=>renderer.Draw(g,Session,DeferOverlay,context=>app.Viewport.DrawBackground(context,CurrentBackdrop));
    public override void MouseDown(int x,int y,int clicks){if(!mDisabled)Session.MouseDown(x,y,app.Preferences.SmartSelection);}
    public override void MouseDrag(int x,int y){if(!mDisabled)Session.MouseDrag(x,y);}
    public override void MouseUp(int x,int y,int clicks)=>Session.MouseUp(x,y);
    public void ButtonDepress(int id){if(!mDisabled)Session.ButtonDepress(id,app.SetUiState);}
    public void ButtonPress(int id)=>app.PlaySample(Res.SOUND_CLICK);
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}
    public void ButtonMouseEnter(int id){}
    public void ButtonMouseLeave(int id){}
    public void ButtonMouseMove(int id,int x,int y){}
    private static void DestroyImage(object image)=>((Image)image).Dispose();
    public override void Dispose()
    {
        if(disposed)return;disposed=true;effects.DestroyNative(DestroyImage,()=>{});
        Board.PointsManager.DestroyNative(point=>point.DestroyNative(DestroyImage),()=>{});
        foreach(var child in owned){RemoveWidget(child);child.Dispose();}owned.Clear();backdrops.Dispose();base.Dispose();
    }
    private sealed class OverlayProxy(OriginalBlitzBoardScreen owner):Widget
    {
        public override void Draw(Graphics g)=>owner.renderer.DrawOverlay(g,owner.Session,DeferOverlay);
    }
    private sealed class PointsWidget(OriginalBlitzBoardScreen owner):Widget
    {
        public override void Resize(int x,int y,int width,int height)
        {base.Resize(x,y,width,height);var p=owner.Board.PointsManager.Storage;p.Int(0x24,x);p.Int(0x28,y);p.Int(0x2c,width);p.Int(0x30,height);mClip=false;mMouseVisible=false;}
        public override void Update()=>owner.Session.UpdatePoints((key,text)=>NativeFont(key).StringWidth(text),DestroyImage);
        public override void Draw(Graphics g)=>owner.Board.PointsManager.DrawNative(DeferOverlay);
        public override void DrawOverlay(Graphics g)=>owner.Board.PointsManager.DrawOverlayNative(new(g.PushState,g.PopState,g.Translate,
            color=>g.SetColor(new Color(color.R,color.G,color.B,color.A)),new(255,255,255,255),
            point=>point.DrawNative(new(g.PushState,g.PopState,g.SetColorizeImages,g.SetDrawMode,key=>g.SetFont(NativeFont(key)),
                color=>g.SetColor(new Color(color.R,color.G,color.B,color.A)),(key,text)=>NativeFont(key).StringWidth(text),key=>NativeFont(key).GetAscent(),g.DrawString))));
    }
    private sealed class EffectsWidget(OriginalBlitzBoardScreen owner):Widget
    {
        public override void Resize(int x,int y,int width,int height)
        {base.Resize(x,y,width,height);var p=owner.effects.Storage;p.Int(0x24,x);p.Int(0x28,y);p.Int(0x2c,width);p.Int(0x30,height);mClip=false;mMouseVisible=false;}
        public override void Update()=>owner.Session.UpdateEffects(owner.effects,DestroyImage);
        private BlitzEffectDrawCalls Calls(Graphics g)=>new(g.Translate,g.SetDrawMode,g.SetColorizeImages,
            color=>g.SetColor(new Color(color.R,color.G,color.B,color.A)),(key,x,y,frame)=>g.DrawImageCel(BlitzGemArtwork.Image(key),x,y,frame),DeferOverlay);
        public override void Draw(Graphics g)=>owner.effects.DrawNative(mWidgetManager is not null,Calls(g));
        public override void DrawOverlay(Graphics g)=>owner.effects.DrawOverlayNative(Calls(g));
    }
}
