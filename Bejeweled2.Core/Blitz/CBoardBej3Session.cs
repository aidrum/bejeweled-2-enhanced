namespace Sexy;

// Application, resource, presentation and platform boundaries of the original
// Blitz board. Gameplay dispatch is owned by CBoardBej3Session below.
public sealed class BlitzSessionServices
{
    public required Func<NativePoint> AppSize {get;init;}
    public required Func<uint> BlitzFlags {get;init;}
    public required Func<CPieceBej3State,ulong> PieceOrder {get;init;}
    public required Func<bool> CheatsEnabled {get;init;}
    public required Func<bool> WantsMoveHint {get;init;}
    public required Action<float> SetHintOpacity {get;init;}
    public required Action<bool> SetHintDisabled {get;init;}
    public required BlitzBarCalls Bar {get;init;}
    public required Action<float> SetEffectsAlpha {get;init;}
    public required Action<BlitzEffectData> AddEffect {get;init;}
    public required Action MarkDirty {get;init;}
    public required Func<int,int> GemImageFrameCount {get;init;}
    public required Action<uint> PlaySample {get;init;}
    public required Action<BlitzMatchSound> PlayPanned {get;init;}
    public required Action<CPieceBej3State,int> DestroyPieceChild {get;init;}
    public required IReadOnlyList<NativeColor> DefaultPointColors {get;init;}
    public required Action<BlitzPointData,uint,string> PreparePointFont {get;init;}
    public required Func<double,double,double> Pow {get;init;}
    public required Func<double,double,double> Atan2 {get;init;}
    public required Func<double,double> Cos {get;init;}
    public required Func<double,double> Sin {get;init;}
    public required Func<int> CoinImageHeight {get;init;}
    public required Func<int> GaugeImageWidth {get;init;}
    public required Action<string,int> StretchText {get;init;}
    public required Func<int> AvailableCoins {get;init;}
    public required Action<BlitzRoundSubmission> Submit {get;init;}
    public required Action<int> UpdateCoinWidget {get;init;}
    public required Action<bool> ShowGameOver {get;init;}
    public required NativeColor White {get;init;}
    public NativeCatseyeProcess? CatseyeProcess {get;init;}
    public NativePhoenixPrestigeProcess? PhoenixProcess {get;init;}
    public Action<string,int>? MovingText {get;init;}
}

// Connects original UpdateGame0xa4668 and its translated gameplay callees,
// including FillInBlanks0x99a8c and AddPoints0x932a4. This class only binds
// calls: timing, rules, RNG consumption and ordering stay in those bodies.
// Widget traversal (points/effects), input presentation and the offline app
// flow remain the owner's responsibility, as in the original widget tree.
public sealed class CBoardBej3Session
{
    public CBoardBej3State Board {get;}
    public MTRand LocalRandom {get;}
    public MTRand GlobalRandom {get;}
    public BlitzExplosionState Explosions {get;}
    // Root/foreground/overlay share actual app bounds and gameplay audio.
    // Shared background, progress and storm graphics remain explicit calls.
    public void Draw(BlitzHudProcessState process,BlitzForegroundDrawCalls calls,Action background)
        =>Board.DrawNative(services.AppSize(),process,calls.Gems.Graphics,background,
            ()=>Board.DrawForegroundNative(services.AppSize(),process,calls));
    public void DrawOverlay(BlitzBoardDrawCalls calls)=>Board.DrawOverlayNative(services.AppSize(),calls,services.PlaySample);
    private readonly BlitzSessionServices services;
    private readonly BlitzCollectionCalls collection;
    private readonly BlitzMatchingCalls matching;
    private readonly BlitzSwapUpdateCalls swapping;
    private readonly BlitzSmallExplosionCalls small;
    private readonly BlitzUpdateGameCalls update;
    private readonly BlitzPointConstructorCalls pointConstructor;

    public CBoardBej3Session(CBoardBej3State board,MTRand local,MTRand global,
        BlitzSessionServices services,BlitzExplosionState explosions)
    {
        Board=board;LocalRandom=local;GlobalRandom=global;this.services=services;Explosions=explosions;
        pointConstructor=new(global,services.DefaultPointColors,services.PreparePointFont);
        collection=new(AddPoints,services.PlaySample,services.DestroyPieceChild);
        matching=new(services.BlitzFlags,services.PieceOrder,collection,CreateStorm,services.PlayPanned);
        swapping=new((from,first,second)=>board.FindSets(from,first,second,matching),
            (piece,color)=>board.DoHypergem(piece,color,CreateStorm),
            _=>board.SwapSucceeded(services.PlaySample,AddPoints),services.PlaySample);
        small=new(global,type=>BlitzEffectData.CreateNative(type,global),services.AddEffect,AddPoints,
            piece=>board.MultiplierCollected(piece,collection),DeletePiece,services.Atan2);
        update=new()
        {
            CheatsEnabled=services.CheatsEnabled,WantsMoveHint=services.WantsMoveHint,
            SetHintOpacity=services.SetHintOpacity,SetHintDisabled=services.SetHintDisabled,
            FindSets=()=>board.FindSets(0,null,null,matching),Refill=Refill,
            UpdateMoveData=board.UpdateMoveData,UpdateSwapping=()=>board.UpdateSwapping(swapping),
            UpdateFalling=()=>board.UpdateFalling((resource,pan)=>services.PlayPanned(new(resource,0,pan))),
            TriggerSpecial=piece=>TriggerSpecial(piece,null),CreateLightningStorm=piece=>CreateStorm(piece,2),
            SmallExplode=(piece,x,y,a,b)=>board.SmallExplodeAt(piece,x,y,a,b,small),
            Explode=Explode,DeletePiece=DeletePiece,AddPoints=AddPoints,
            GemImageFrameCount=services.GemImageFrameCount,MarkDirty=services.MarkDirty,PlaySample=services.PlaySample,
            UpdateLightning=UpdateLightning,IsGameIdle=board.IsGameIdle,
            UpdateSpeedBonus=()=>board.UpdateSpeedBonus(services.PlaySample),
            GetGamePct=()=>board.GetGamePct(RoundCalls()),UpdateBar=()=>board.UpdateBar(services.Bar),
            SetEffectsAlpha=services.SetEffectsAlpha,ShowHint=()=>board.ShowHint(services.CheatsEnabled),White=services.White
        };
        if(board.Rare is {} rare)
        {
            var catProcess=services.CatseyeProcess??new();var phoenixProcess=services.PhoenixProcess??new();
            rare.TriggerPrism=(piece,ending,color)=>
            {
                rare.Phoenix.Trigger(board,piece,ending,color,rare.Drops,rare.Rand,rare.Sound);
                rare.Drops.PhoenixExploding=rare.Phoenix.Active;
            };
            rare.UpdateExplosion=()=>
            {
                if(rare.Phoenix.Active)rare.Phoenix.Update(board,services.AppSize(),rare.Sound,
                    (piece,x,y)=>board.CreatePhoenixShards(piece,x,y,global,type=>BlitzEffectData.CreateNative(type,global),services.AddEffect,services.Atan2));
                rare.Drops.PhoenixExploding=rare.Phoenix.Active;
                rare.Phoenix.UpdateSmoke();rare.Phoenix.UpdateRipples();
            };
            rare.UpdateEnding=()=>
            {
                if(rare.Catseye.Active&&rare.Catseye.Delay<1)
                    rare.Catseye.Update(board,rare.Phoenix.Active,catProcess,new(rare.Rand,rare.Sound,
                        (_,x,y)=>Explode(x,y),type=>BlitzEffectData.CreateNative(type,global),services.AddEffect,services.AppSize()));
                if(rare.Prestige.State!=7)rare.Prestige.Update(board,local,rare.Rand,rare.Sound,rare.Phoenix,rare.Drops,
                    phoenixProcess,services.AppSize(),services.MovingText??services.StretchText);
            };
        }
    }

    public void UpdateGame()=>Board.UpdateGame(GlobalRandom,update);
    // Widget owners invoke these at their original child traversal positions;
    // they are deliberately not folded into the board's UpdateGame body.
    public void UpdatePoints(Func<uint,string,int> width,Action<object> destroyImage)=>
        Board.PointsManager.UpdateNative(width,services.Pow,destroyImage,services.MarkDirty);
    public void UpdateEffects(BlitzEffectsManagerState manager,Action<object> destroyImage)=>
        manager.UpdateNative(services.AppSize(),GlobalRandom,services.MarkDirty,destroyImage);
    public void Refill()=>Board.FillInBlanks(true,LocalRandom,services.BlitzFlags(),services.PlaySample);
    public void AddPoints(BlitzAddPointsRequest request)=>Board.AddPoints(request,pointConstructor,services.Pow);
    public bool TrySwap(CPieceBej3State piece,int row,int col,byte force,byte player)=>
        Board.TrySwap(piece,row,col,force,player,LocalRandom,collection);
    public void MouseDown(int x,int y,bool smartSelection=true)=>Board.MouseDown(x,y,services.PlaySample,services.PlayPanned,smartSelection);
    public void MouseDrag(int x,int y)=>Board.MouseDrag(x,y,services.PlaySample);
    public void MouseUp(int x,int y)=>Board.MouseUp(x,y,services.PlaySample);
    public void ButtonDepress(int id,Action<int> setInterface)=>Board.ButtonDepress(id,services.CheatsEnabled,services.MarkDirty,setInterface);
    public void Pause(bool controls,bool visible)=>Board.Pause(controls,visible,services.MarkDirty);
    public void Unpause(bool controls)=>Board.Unpause(controls,services.MarkDirty);
    public void AbandonRound()=>Board.AbandonRound(services.AvailableCoins,services.Submit);

    // Real outer0x8a370 -> DoUpdate0xa721c -> UpdateGame0xa4668. Override
    // both gameplay callbacks so a host cannot accidentally keep a probe
    // update or swap implementation when it supplies its interface services.
    public void Update(BlitzProcessState process,NativePlayerStatistics profile,BlitzDoUpdateCalls ui)=>
        Board.Update(process,LocalRandom,GlobalRandom,profile,BindInterface(ui));
    public void DoUpdate(NativePlayerStatistics profile,BlitzDoUpdateCalls ui)=>
        Board.DoUpdate(GlobalRandom,profile,BindInterface(ui));
    private BlitzDoUpdateCalls BindInterface(BlitzDoUpdateCalls ui)=>new()
        {
            AppSize=ui.AppSize,HasTransitionOverlay=ui.HasTransitionOverlay,ResizeTransitionOverlay=ui.ResizeTransitionOverlay,
            MarkDirty=ui.MarkDirty,PlaySample=ui.PlaySample,StretchText=ui.StretchText,HasDialog=ui.HasDialog,
            MousePosition=ui.MousePosition,MouseDrag=MouseDrag,
            TrySwap=(piece,row,col,force,player)=>TrySwap(piece,row,col,force,player),
            UpdateInterface=ui.UpdateInterface,HasLeaderboardWidget=ui.HasLeaderboardWidget,
            SetLeaderboardBackdrop=ui.SetLeaderboardBackdrop,PrepareBackdrops=ui.PrepareBackdrops,
            ProcessBackdrops=ui.ProcessBackdrops,UpdateGame=UpdateGame
        };

    private CEffectState CreateStorm(CPieceBej3State piece,int type)=>Board.CreateLightningStorm(piece,type,services.AppSize());
    private bool TriggerSpecial(CPieceBej3State piece,CPieceBej3State? source)=>
        Board.TriggerSpecial(piece,source,LocalRandom,services.AppSize());
    private void DeletePiece(ref CPieceBej3State? piece)=>Board.DeletePiece(ref piece,collection);
    private BlitzRoundEndCalls RoundCalls()=>new(services.BlitzFlags,services.AppSize(),services.CoinImageHeight(),
        services.GaugeImageWidth(),services.StretchText,collection,services.AvailableCoins,services.Submit,
        services.UpdateCoinWidget,services.ShowGameOver);
    private void Explode(int x,int y)=>Board.ExplodeAt(x,y,Explosions,new(GlobalRandom,
        type=>BlitzEffectData.CreateNative(type,GlobalRandom),services.AddEffect,AddPoints,TriggerSpecial,DeletePiece,
        Board.DestroyLightningStorm,services.Atan2));
    private void UpdateLightning()
    {
        var runtime=new BlitzStormRuntimeCalls(LocalRandom,GlobalRandom,services.AppSize(),TriggerSpecial,
            services.PlaySample,services.PlayPanned,services.Atan2,services.Cos,services.Sin);
        Board.UpdateLightning(new(storm=>storm.UpdateNative(runtime),TriggerSpecial,
            type=>BlitzEffectData.CreateNative(type,GlobalRandom),services.AddEffect,GlobalRandom,services.PlaySample,
            Board.DestroyLightningStorm,Refill));
    }
}
