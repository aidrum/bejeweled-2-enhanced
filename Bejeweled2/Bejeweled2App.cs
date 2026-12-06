namespace Sexy;

public sealed partial class Bejeweled2App : SexyAppBase
{
    private readonly bool inspectResources;
    private ResourceInspectionWidget? inspection;
    private readonly OriginalInterfaceWidget?[] screens=new OriginalInterfaceWidget?[24];
    private readonly NativeInterfaceApp interfaceState=new();
    private OriginalInterfaceHost? interfaceHost;
    private OriginalBoardScreen? boardScreen;
    private OriginalPuzzleBoardScreen? puzzleScreen;
    private OriginalBlitzBoardScreen? blitzBoardScreen;
    private OriginalBlitzBoardOverlay? blitzOverlay;
    private OriginalOrdinaryBoardOverlay? ordinaryOverlay;
    private NativeBlitzAccountCalls? blitzAccountCalls;
    private static readonly NativeProcessClock processClock=new(()=>
        (double)(DateTime.UtcNow.Ticks-new DateTime(2001,1,1,0,0,0,DateTimeKind.Utc).Ticks)/TimeSpan.TicksPerSecond);
    private static readonly BlitzExplosionState blitzExplosions=new();
    private static readonly BlitzHudProcessState blitzHud=new();
    private readonly string blitzLaunch=unchecked((int)DateTimeOffset.UtcNow.ToUnixTimeSeconds()).ToString(System.Globalization.CultureInfo.InvariantCulture);
    private MobileGameMode selectedMode;
    // Session-only menu continuity. These never enter profile/save payloads.
    private bool keepGameMenuBackdrop,keepFinaleMenuMusic;
    private bool blitzMusicRound,blitzMusicContext,keepBlitzEndingMusic;
    private readonly OriginalProfileStore profileStore;
    private readonly OriginalBlitzCacheStore blitzCacheStore;
    private bool interfaceInputLocked;
    private OriginalActionSheet? actionSheet;
    private OriginalAlertWidget? boardAlert;
    private readonly List<OriginalAlertWidget> boardAlerts=[];
    private bool disposed;
    private readonly NativeBlitzEntry blitzEntry=new();
    public MobileGameMode SelectedMode=>selectedMode;
    internal bool UsesBlitzArtwork(int state)=>state is 5 or 11 or 16 or 17 or 18 or 19 or 24 or 25 or 29 or 30 or 31 or 32 or 33 or 34 or 35 or 36 or 37
        ||selectedMode==MobileGameMode.Blitz&&state is 13 or 14 or 20 or 21 or 22 or 23;
    public bool IsBlitzArtwork=>UsesBlitzArtwork(interfaceState.State);
    public CBoardBej2State? CurrentBoard=>puzzleScreen?.Board??boardScreen?.View.Board;
    public CBoardBej3State? CurrentBlitzBoard=>blitzBoardScreen?.Board;
    public NativePlayerStatistics Profile {get;}
    public HostPreferences Preferences {get;}
    public MoreGamesContent MoreGames {get;}
    public NativeBlitzAccount BlitzAccount {get;}
    public OfflineBlitzFeatures BlitzFeatures {get;}
    public NativeAppStatistics Statistics {get;}=new();
    public bool TutorialNeeded(int id)=>Profile.TutorialNeeded(id);
    public override SoundInstance PlaySample(int sound,int pan,bool looping)
    {
        bool warp=sound==Res.SOUND_WHIRLPOOL_START||sound==Res.SOUND_WHIRLPOOL_END;
        // PC Board::Update0x5a2d15, call0x5a3e02: one complete sample
        // starts on the whirlpool flag. PC Hyperspace has no second sample.
        if(warp&&Preferences.SlowHyperspace)
        {
            if(sound==Res.SOUND_WHIRLPOOL_END)return null!;
            sound=PcPresentationResources.Whirlpool;
        }
        // PC0x5dbe9a changes each new instance before Play. The two mobile
        // warp samples share the PC whirlpool sound's role. Retained ordinary
        // boards keep their PC pitch on menus; entering Blitz clears it.
        bool blitz=interfaceState.State is 18 or 19 or 24 or 29 or 30 or 31 or 32 or 33 or 34 or 35||selectedMode==MobileGameMode.Blitz;
        double pitch=!blitz&&CurrentBoard is {PcSecretRules:true}?PcSecretAudio.Pitch(selectedMode,warp):0;
        if(pitch==0)return base.PlaySample(sound,pan,looping);
        var instance=mSoundManager?.GetSoundInstance(unchecked((uint)sound));
        if(instance is null)return null!;
        instance.AdjustPitch(pitch);if(pan!=0)instance.SetPan(pan);instance.Play(looping);return instance;
    }
    public void SetTutorialNeeded(int id,bool needed)
    {
        if(needed)Profile.EnableTutorial(id);else Profile.DisableTutorial(id);
        if(id==6 && boardScreen?.View.Board is {} board)
        {if(needed)board.TutorialFlags&=~(1u<<id);else board.TutorialFlags|=1u<<id;}
    }
    // Native app 0x0015b2f0 flag/controller gate. iOS AudioSession ownership is
    // replaced by the host's independent OpenAL music output.
    public void EnableTrackerMusic(bool enabled)
    {if(mMusicEnabled==enabled)return;mMusicEnabled=enabled;mMusicInterface.Enable(enabled);}
    public OriginalGameSaveStore Saves {get;}
    public BoardGemRenderer GemRenderer {get;}=new();
    public BlitzStarGemRenderer BlitzStarGems {get;}=new();
    public OriginalBackdropImages BackdropImages {get;}=new();
    public PcMenuBackdrop? MenuBackdrop {get;private set;}
    public OriginalBackdropLease? RetainMenuBackdrop(bool landscape)
        =>keepGameMenuBackdrop?BackdropImages.Retain(landscape):null;
    // Snapshot what the menu actually displays, before a new board replaces
    // the shared app image pair. Null denotes the original menu artwork.
    public OriginalBackdropLease? RetainDisplayedMenuBackdrop()
        =>(screens[2] as OriginalMenuBackgroundWidget)?.RetainDisplayedBackdrop();
    public OriginalViewport Viewport {get;}=new();
    private PcSecretPresentation? secretCodes;
    public PcSecretPresentation SecretCodes=>secretCodes??=new(this);
    public override TRect DisplayRect=>Viewport.ClipBounds;
    private bool viewportLayoutPending;
    private OriginalLoadingScreen? loadingScreen;
    private IEnumerator<float>? resourceLoading;
    private float resourceProgress;
    private bool loadingFrameShown;

    public override void UpdateFrames()
    {
        bool displayChanged=Viewport.Refresh(mWidth,mHeight,mScreenScales);
        viewportLayoutPending|=displayChanged;
        if(displayChanged&&Main.IsMobile)Console.WriteLine($"[display] surface={mScreenScales.mWidth}x{mScreenScales.mHeight} canvas={Viewport.Bounds.mX},{Viewport.Bounds.mY},{Viewport.Bounds.mWidth},{Viewport.Bounds.mHeight} safe={Viewport.SafeBounds.mX},{Viewport.SafeBounds.mY},{Viewport.SafeBounds.mWidth},{Viewport.SafeBounds.mHeight}");
        if(loadingScreen is not null)
        {
            if(loadingFrameShown)
            {
                loadingFrameShown=false;
                var budget=System.Diagnostics.Stopwatch.StartNew();
                bool complete=false;
                do
                {
                    if(!resourceLoading!.MoveNext()){complete=true;break;}
                    resourceProgress=resourceLoading.Current;
                }while(budget.Elapsed.TotalMilliseconds<8);
                if(complete)
                {
                    resourceLoading.Dispose();resourceLoading=null;
                    loadingScreen.Dispose();loadingScreen=null;
                    if(inspectResources)OpenResourceInspection();else OpenMainMenu();
                }
                // Loading work must not consume the menu entrance or run more
                // load batches through fixed-step catch-up before another Draw.
                XnaGame.ResetElapsedTime();
            }
            loadingScreen?.State.Update(resourceProgress);
            return;
        }
        if(viewportLayoutPending&&interfaceState.OutstandingTransitions==0)
        {
            foreach(var screen in screens)screen?.RefreshViewportLayout();
            viewportLayoutPending=false;
        }
        if(interfaceState.OutstandingTransitions==0)(screens[14] as OriginalMoreGamesWidget)?.RefreshDownloadedContent();
        if(screens[2]?.mVisible==true)MenuBackdrop?.Update(Preferences.PcBackgrounds&&!keepGameMenuBackdrop&&
            secretCodes?.State is {Nausea:true,Backdrop:PcSecretBackdrop.Normal});
        secretCodes?.Update(screens[2]?.mVisible==true&&!IsBlitzArtwork);
        base.UpdateFrames();
        CheckUpdatePrompt();
    }

    // Native loading0x3c23c registers the two atlas-backed timer-font paths
    // through AddSharedImage0x15d3f0 before loading Main's .dat fonts. The
    // bundle has no separate bitmaps for these paths. Borrow the same atlas
    // images here, as the original shared-image lookup does.
    public override Image GetImage(string path,bool commitBits)
    {
        string name=Path.GetFileNameWithoutExtension(path.Replace('\\','/'));
        uint key=name switch{"ContinuumBold_TimerGlow_layer0"=>0x2f61b4u,"ContinuumBold_TimerGlow_layer1"=>0x2f61f4u,_=>0};
        if(key!=0&&Res.NativeImages.TryGetValue(key,out var image))return image;
        var loaded=base.GetImage(path,commitBits);
        string normalized=path.Replace('\\','/');
        if(loaded is not null&&(normalized.Contains("/backdrops/",StringComparison.OrdinalIgnoreCase)||normalized.Contains("/pc-backdrops/",StringComparison.OrdinalIgnoreCase)||normalized is "images/PcMenu" or "images/Starfield"))SecretCodes.RegisterBackdrop(loaded);
        return loaded!;
    }

    public Bejeweled2App(Main host, bool inspectResources = false) : base(host)
    {
        this.inspectResources = inspectResources;
        Preferences=new(applicationStoragePath);Preferences.Load();
        MoreGames=new(applicationStoragePath);
        if(!inspectResources&&Environment.GetEnvironmentVariable("SEXY_DEBUG_SCRIPT") is null)_=MoreGames.StartAsync();
        if(Preferences.CheckForUpdates&&!inspectResources)_=updateChecker.StartAsync();
        profileStore=new(applicationStoragePath);Profile=NativePlayerStatistics.CreateNative(profileStore.Read());
        blitzCacheStore=new(applicationStoragePath);
        BlitzAccount=new(blitzCacheStore.Read()??NativeBlitzCache.CreateNative());
        BlitzFeatures=new(BlitzAccount);
        rareStore=new(applicationStoragePath);RareOffers=rareStore.Read();
        Saves=new OriginalGameSaveStore(applicationStoragePath);
        mAutoStartLoadingThread = false;
        mProdName = "Bejeweled 2";
        mMusicInterface.Dispose();
        mMusicInterface=new OriginalTrackerMusicInterface();
        // Original app initialization 0x00039ec8 reads these native doubles.
        SetSfxVolume(Profile.SfxVolume);SetMusicVolume(Profile.MusicVolume);EnableTrackerMusic(Profile.PlayUserMusic==0);
    }

    public override void Init()
    {
        // SexyAppBase::Init0x15c4b0 checks shutdown, calls clock0x19eae4,
        // then srandom at0x15c550. Normal startup calls Init once; another
        // explicit Init reseeds, while constructing/replacing boards does not.
        if(mShutdown)return;
        NativeRandomSources.Process.Libc.Seed(processClock.Milliseconds());
        base.Init();
        mInitialized=true; // Original byte+6d is set when Init completes.
    }

    public override void Start()
    {
        Viewport.Refresh(mWidth,mHeight,mScreenScales);
        loadingScreen=new(this);resourceLoading=LoadGameResources().GetEnumerator();
    }
    public override void DrawGame(Microsoft.Xna.Framework.GameTime gameTime)
    {
        if(loadingScreen is null)
        {
            secretCodes?.BeginFrame();
            try{base.DrawGame(gameTime);}finally{secretCodes?.EndFrame();}
            return;
        }
        var g=GlobalStaticVars.g;g.Reset();g.mClipRect=DisplayRect;g.BeginFrame();g.SetColorizeImages(false);
        loadingScreen.Draw(g,Viewport.Bounds,Viewport.SafeBounds);
        g.EndFrame();loadingFrameShown=true;
    }
    private IEnumerable<float> LoadGameResources()
    {
        foreach(float progress in Res.LoadSteps(mResourceManager))
            yield return progress*Res.LoadingTaskCount/(Res.LoadingTaskCount+3);
        if(!mMusicInterface.LoadMusic(0,"music/BeyondNetwork.it"))throw new IOException("Original tracker music is missing.");
        yield return (float)(Res.LoadingTaskCount+1)/(Res.LoadingTaskCount+3);
        ((OriginalTrackerMusicInterface)mMusicInterface).LoadPcBlitzMusic();
        yield return (float)(Res.LoadingTaskCount+2)/(Res.LoadingTaskCount+3);
        GemRenderer.PreparePowerGemCache();
        MenuBackdrop=new(this);
        LoadMobileMenuBackdrops();
        yield return 1f;
    }

    // GameApp0x36458: update the app direction before the framework changes
    // dimensions and traverses attached widgets (SexyAppBase0x15cdd4).
    public override void InterfaceOrientationChanged(UI_ORIENTATION orientation)
    {
        interfaceState.SetOrientation((int)orientation);
        base.InterfaceOrientationChanged(orientation);
    }

    private void OpenMainMenu()
    {
        if(inspection is not null){mWidgetManager.RemoveWidget(inspection);inspection=null;}
        if(interfaceHost is null)
        {
            var calls=new NativeInterfaceAppCalls(slot=>screens[slot] is not null,
                (slot,state,role,direction)=>screens[slot]!.SetUiState(state,role,direction),
                (slot,state)=>screens[slot]!.CompleteUiTransition(state),locked=>interfaceInputLocked=locked,
                _=>{},_=>{},()=>mWidgetManager.UpdateFrame());
            interfaceHost=new(this,interfaceState,calls);
            screens[2]=new OriginalMenuBackgroundWidget(interfaceHost,()=>
                (boardScreen is not null||blitzBoardScreen is not null)&&
                (boardScreen?.mVisible==true||blitzBoardScreen?.mVisible==true||screens[8]?.mVisible==true));
            screens[3]=new OriginalMainMenuWidget(interfaceHost,TutorialNeeded,PlayMenuMusicCue,
                new(mode=>selectedMode=mode,OpenBoardOrResume,OpenBlitz,id=>SetTutorialNeeded(id,false),SetUiState));
            screens[6]=new OriginalOptionsWidget(interfaceHost);
            screens[22]=new OriginalOptionsWidget(interfaceHost,true); // Blitz subclass0x100d48, app+0x234.
            screens[20]=new OriginalBlitzBoostWidget(interfaceHost,()=>{selectedMode=MobileGameMode.Blitz;StartBlitzBoard();},BlitzLobbyAccountButton,
                ()=>blitzBoardScreen?.CurrentBackdrop??((OriginalBlitzLobbyWidget)screens[8]!).CurrentBackdrop);
            screens[13]=new OriginalHelpWidget(interfaceHost); // Native startup0x3a578 and role table.
            screens[14]=new OriginalMoreGamesWidget(interfaceHost);
            screens[7]=new OriginalHighScoreWidget(interfaceHost); // Native startup constructs its category once.
            screens[16]=new OriginalBlitzNoticeWidget(interfaceHost); // Original0xf1594, app+21c.
            screens[17]=new OriginalBlitzNoticeWidget(interfaceHost); // Coin Bonus, app+220.
            screens[18]=new OriginalBlitzNoticeWidget(interfaceHost); // Same class at+224, shared states25/37.
            screens[2]!.mZOrder=0;screens[3]!.mZOrder=1;screens[6]!.mZOrder=3;
            screens[7]!.mZOrder=4;
            screens[16]!.mZOrder=4;screens[17]!.mZOrder=4;screens[18]!.mZOrder=4;
            screens[22]!.mZOrder=3;
            screens[20]!.mZOrder=3;
            screens[13]!.mZOrder=4;
            screens[14]!.mZOrder=4;
        }
        interfaceState.SetState(2,interfaceHost.Calls); // Native app startup 0x0003a578.
    }

    private void OpenBoardOrResume()
    {
        // Native 0x000380a8: save existence chooses the original dialog id 9.
        if(Saves.Read(selectedMode) is null){OpenBoard(false);return;}
        if(actionSheet is not null)return;
        // User-requested PC-style Endless entry: resume directly through
        // the same native loader instead of offering to discard this save.
        if(selectedMode==MobileGameMode.Endless){OpenBoard(true);return;}
        actionSheet=new(this,new[]{(1000,"CONTINUE")},(1003,"CANCEL"),result=>
        {actionSheet=null;if(result!=1003)OpenBoard(result==1000);},"You have a saved game in progress.",(1001,"NEW GAME"));
        actionSheet.Present();
    }
    public void OpenSecretMode(MobileGameMode mode)
    {
        if(mode is not (MobileGameMode.Original or MobileGameMode.Hyper or MobileGameMode.Cognito or MobileGameMode.Finity or MobileGameMode.Twilight))throw new ArgumentOutOfRangeException(nameof(mode));
        selectedMode=mode;OpenBoardOrResume();
    }
    // Original GameApp entry0x3710c and dialog35 result0x36afc. The original
    // Original first-run Help and offline dialog precede the leaderboard.
    public void OpenBlitz()
    {
        secretCodes?.Reset();
        if(interfaceHost is null)return;
        keepGameMenuBackdrop=false;keepFinaleMenuMusic=false;
        PlayBlitzLobbyMusic();
        if(screens[8] is null)
        {
            screens[8]=new OriginalBlitzLobbyWidget(interfaceHost,new(()=>screens[8]!.mDisabled,
                ()=>BlitzAccount.BoostsEnabled,()=>((OriginalBlitzLobbyWidget)screens[8]!).ResetMessage(),
                mode=>selectedMode=mode,
                StartBlitzBoard,
                SetUiState,BlitzLobbyAccountButton));
            screens[8]!.mZOrder=2;
        }
        blitzEntry.Open(new(TutorialNeeded,BlitzAccount.Query,BlitzAccount.Acknowledge,()=>interfaceState.State,SetUiState,request=>
        {
            // User-requested offline-only entry: acknowledge dialog35 without
            // presenting its retired Facebook/network prompt. Native tutorials
            // and the offline lobby/game/account path remain unchanged.
            NativeBlitzEntry.OfflineDialogResult(request.PlayId,SetUiState);
        }));
    }
    private void BlitzLobbyAccountButton(int id)
    {
        if(actionSheet is not null)return;
        var request=NativeBlitzLobby.OfflineAccountButton(id,false,BlitzAccount.HasSession)
            ??throw new NotSupportedException($"Account action{id} requires its separate native session path.");
        actionSheet=new(this,Array.Empty<(int,string)>(),(request.CancelId,request.CancelLabel),_=>actionSheet=null,request.Message);
        actionSheet.Present();
    }
    private void OpenBoard(bool resume)
    {
        if(selectedMode==MobileGameMode.Blitz){StartBlitzBoard();return;}
        if(interfaceHost is null)return;
        keepGameMenuBackdrop=true;keepFinaleMenuMusic=false;
        ClosePuzzle();
        RemoveAllBoardAlerts();
        // Native 0x00036868 replaces the old board, including its interface
        // clocks/role, before constructing the next board (also for Continue).
        if(boardScreen is not null){if(boardScreen.mParent is not null)mWidgetManager.RemoveWidget(boardScreen);boardScreen.Dispose();}
        if(blitzBoardScreen is not null){if(blitzBoardScreen.mParent is not null)mWidgetManager.RemoveWidget(blitzBoardScreen);blitzBoardScreen.Dispose();blitzBoardScreen=null;}
        if(blitzOverlay is not null){if(blitzOverlay.mParent is not null)mWidgetManager.RemoveWidget(blitzOverlay);blitzOverlay.Dispose();blitzOverlay=null;screens[5]=null;}
        if(ordinaryOverlay is null){ordinaryOverlay=new(interfaceHost,()=>boardScreen);screens[5]=ordinaryOverlay;ordinaryOverlay.mZOrder=3;}
        boardScreen=new(interfaceHost,ordinaryOverlay);screens[4]=boardScreen;boardScreen.mZOrder=2;
        boardScreen.StartBoard(selectedMode,resume);
        // Loading must not become fixed-step catch-up frames of the reveal.
        XnaGame.ResetElapsedTime();
        boardScreen.SetUiState(interfaceState.State,0,interfaceState.LayoutDirection);
        // Cognito's PLAY AGAIN replaces the board while the app is already
        // in gameplay. The native dispatcher skips repeated app states, so
        // activate the replacement screen explicitly through its usual intro.
        if(interfaceState.State==20)boardScreen.SetUiState(20,1,interfaceState.LayoutDirection);
        else interfaceState.SetState(20,interfaceHost.Calls);
    }
    private void ClosePuzzle()
    {
        if(puzzleScreen is null)return;
        if(puzzleScreen.mParent is not null)mWidgetManager.RemoveWidget(puzzleScreen);
        puzzleScreen.Dispose();puzzleScreen=null;screens[4]=null;
    }
    public void OpenPuzzle()
    {
        if(interfaceHost is null)return;
        keepGameMenuBackdrop=true;keepFinaleMenuMusic=false;
        RemoveAllBoardAlerts();ClosePuzzle();
        if(boardScreen is not null){if(boardScreen.mParent is not null)mWidgetManager.RemoveWidget(boardScreen);boardScreen.Dispose();boardScreen=null;}
        if(blitzBoardScreen is not null){if(blitzBoardScreen.mParent is not null)mWidgetManager.RemoveWidget(blitzBoardScreen);blitzBoardScreen.Dispose();blitzBoardScreen=null;}
        if(ordinaryOverlay is not null){if(ordinaryOverlay.mParent is not null)mWidgetManager.RemoveWidget(ordinaryOverlay);ordinaryOverlay.Dispose();ordinaryOverlay=null;}
        if(blitzOverlay is not null){if(blitzOverlay.mParent is not null)mWidgetManager.RemoveWidget(blitzOverlay);blitzOverlay.Dispose();blitzOverlay=null;}
        screens[5]=null;selectedMode=MobileGameMode.Puzzle;
        puzzleScreen=new(interfaceHost);puzzleScreen.mZOrder=2;screens[4]=puzzleScreen;
        XnaGame.ResetElapsedTime();
        puzzleScreen.SetUiState(interfaceState.State,0,interfaceState.LayoutDirection);SetUiState(20);
    }
    private NativeBlitzAccountCalls BlitzCalls()
    {
        if(blitzAccountCalls is not null)return blitzAccountCalls;
        int Time()=>unchecked((int)DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        var device=System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture+"+"+
            System.Runtime.InteropServices.RuntimeInformation.OSDescription.Replace(',','-'); // Platform metadata adaptation.
        void Refresh()=>((OriginalBlitzLobbyWidget)screens[8]!).RefreshAccountRow();
        blitzAccountCalls=new(Time,()=>true, // Local unlocked-account service; no SDK identity.
            (game,statistics)=>NativeBlitzAccount.FormatStatistics(126,unchecked((ulong)(BlitzAccount.Cache.LocalUser?.Uid??0)),statistics,device,blitzLaunch),
            (completed,statistics)=>
            {
                // Native PostStats0xb9288 first checks statsEnable. Network
                // transport is retired; the original statsLine stays cached.
                if(BlitzAccount.Cache.StatsEnable)Console.WriteLine("[blitz] retired statistics transport unavailable");
            },balance=>((OriginalBlitzLobbyWidget)screens[8]!).SetBalance(balance,false),
            ()=>BlitzAccount.CheckTournament(Time(),()=>
            {
                if(BlitzAccount.State!=0||BlitzAccount.HasSession)throw new NotSupportedException("Online tournament logout is a separate bridge path.");
            },()=>{blitzCacheStore.Write(BlitzAccount.Cache);}),
            ()=>BlitzAccount.UpdateOfflineLeaderboard(Refresh),
            NativeBlitzProgression.LevelForXp,
            operation=>{if(operation==5)BlitzFeatures.CommitProgress();blitzCacheStore.Write(BlitzAccount.Cache);},
            value=>BlitzAccount.Cache.BoostValidation=value,
            ()=>BlitzFeatures.ResolveBoostedGame(BlitzCalls()));
        return blitzAccountCalls;
    }
    // Native OpenBoard0x36868's mode9 branch, including its initial role0
    // assignment before app.SetState20. Native Blitz has no ordinary mode save.
    private void StartBlitzBoard()
    {
        if(interfaceHost is null||screens[8] is not OriginalBlitzLobbyWidget lobby)return;
        keepGameMenuBackdrop=false;keepFinaleMenuMusic=false;
        ClosePuzzle();
        RemoveAllBoardAlerts();
        if(boardScreen is not null){if(boardScreen.mParent is not null)mWidgetManager.RemoveWidget(boardScreen);boardScreen.Dispose();boardScreen=null;}
        if(ordinaryOverlay is not null){if(ordinaryOverlay.mParent is not null)mWidgetManager.RemoveWidget(ordinaryOverlay);ordinaryOverlay.Dispose();ordinaryOverlay=null;screens[5]=null;}
        if(blitzBoardScreen is not null){if(blitzBoardScreen.mParent is not null)mWidgetManager.RemoveWidget(blitzBoardScreen);blitzBoardScreen.Dispose();}
        if(blitzOverlay is null){blitzOverlay=new(interfaceHost,()=>blitzBoardScreen);screens[5]=blitzOverlay;blitzOverlay.mZOrder=3;}
        blitzBoardScreen=new(interfaceHost,blitzOverlay,lobby,processClock,BlitzCalls(),blitzExplosions,blitzHud);screens[4]=blitzBoardScreen;blitzBoardScreen.mZOrder=2;
        // PC extension:0x40e620 requests Blitz/Play before board entry.
        // Disabling the port option retains the iOS0x36aa4 silence policy.
        blitzMusicContext=true;blitzMusicRound=true;keepBlitzEndingMusic=false;
        if(Preferences.BlitzInGameMusic)((OriginalTrackerMusicInterface)mMusicInterface).StartPcBlitzMusic();
        else mMusicInterface.StopMusic();
        blitzBoardScreen.SetUiState(interfaceState.State,0,interfaceState.LayoutDirection);
        interfaceState.SetState(20,interfaceHost.Calls);
        Console.WriteLine("[blitz] original CBoardBej3 session opened");
    }
    public void CompleteBlitzRound()
    {
        Console.WriteLine($"[blitz] completed score={CurrentBlitzBoard?.Score} coins={BlitzAccount.Cache.CurrentGame?.Coins} balance={BlitzAccount.AvailableCoins()}");
        NativeBlitzEntry.CompleteRound(new(TutorialNeeded,BlitzAccount.Query,BlitzAccount.Acknowledge,()=>interfaceState.State,SetUiState,
            _=>throw new InvalidOperationException("Completion does not request the entry dialog.")));
        SaveProfile();
    }
    public void StartFreshBoard()=>OpenBoard(false); // Native 0x00036868, result PLAY.
    public void ShowGameOver()
    {
        if(interfaceHost is null)return;
        // Native app 0x00036794 deletes the completed mode save before routing.
        Saves.Delete(selectedMode);
        if(screens[10] is null){screens[10]=new OriginalGameOverWidget(interfaceHost);screens[10]!.mZOrder=4;}
        if(Statistics.HighScorePosition!=-1)
        {
            PlaySample(Statistics.HighScorePosition==0?Res.SOUND_INCREDIBLE:Res.SOUND_EXCELLENT);
            if(screens[9] is null){screens[9]=new OriginalHighScoreNameWidget(interfaceHost);screens[9]!.mZOrder=4;}
            SetUiState(21);return;
        }
        PlaySample(Res.SOUND_GAME_OVER);
        SetUiState(22);
    }
    public void ReturnToMainMenu()
    {
        OpenMainMenu(); // Native retains the hidden board until replacement/destruction.
    }
    public void SetUiState(int state)
    {if(interfaceHost is not null)interfaceState.SetState(state,interfaceHost.Calls);}
    // Options ButtonDepress id 1 (0x0001673c), result callback 0x00015cbc
    // dialog id 0: ordinary modes offer SAVE AND QUIT (1002) and CANCEL (1003).
    public void ShowSaveAndQuit()
        =>OptionsButton(1,interfaceState.State);
    public void OptionsButton(int id,int state)
    {
        if(actionSheet is not null)return;
        int dialog=-1;string? message=null;(int,string)? cancel=null;var choices=new List<(int,string)>();
        // The original shared callback invokes0x92ffc: submit flag0, rather
        // than construct a replacement board. Restart's next screen is32.
        void Restart()=>(blitzBoardScreen?.Session??throw new InvalidOperationException("No Blitz round is active.")).AbandonRound();
        bool RestartGate()=>BlitzAccount.Query(0xb4)!=0;
        var calls=new NativeOptionsActionCalls(SetUiState,value=>dialog=value,value=>message=value,
            (key,label)=>choices.Add((key,label)),(key,label)=>cancel=(key,label),Present,
            Restart,RestartGate,
            ()=>throw new NotSupportedException("Blitz restart message is not translated yet."));
        NativeOptionsActions.Button(id,state,(int)selectedMode,calls);
        void Present()
        {
            actionSheet=new(this,choices,cancel,result=>
            {
                actionSheet=null;
                // Host I/O failure guard: retain the board if its write failed.
                if(dialog==0 && result==1002 && selectedMode==MobileGameMode.Puzzle){if(puzzleScreen?.Save()!=true)return;}
                else if(dialog==0 && result==1002 && selectedMode!=MobileGameMode.Blitz && boardScreen?.View.SaveCurrentBoard()!=true)return;
                NativeOptionsActions.Result(dialog,result,(int)selectedMode,new(SetUiState,url=>OpenURL(url),Restart,RestartGate));
            },message,blitzStyle:selectedMode==MobileGameMode.Blitz&&state is 5 or 29 or 33);
            actionSheet.Present();
        }
    }
    // Native app 0x00037790; result handler 0x00036afc, dialog 23.
    public void ShowResetScores()
    {
        if(actionSheet is not null)return;
        actionSheet=new(this,Array.Empty<(int,string)>(),(1003,"CANCEL"),result=>
        {actionSheet=null;if(result==1002)Profile.ResetHighScores();},null,(1002,"RESET SCORES"));
        actionSheet.Present();
    }
    // WinDMApp 0x00036178/0x00036190: custom Dialogoid widgets call the
    // board's visible Pause/Unpause. App +0x60 counts a different dialog
    // container; incrementing it here incorrectly bypasses tutorial animation.
    public override void ModalOpen(){CurrentBoard?.Pause(true,false);blitzBoardScreen?.Session.Pause(true,false);}
    public override void ModalClose(){CurrentBoard?.Unpause(true);blitzBoardScreen?.Session.Unpause(true);}

    public void ShowBoardAlert(OriginalDialogRequest request)
    {
        // Native +0x3348 tracks the newest widget; presentation does not
        // dismiss an existing Alert. Preserve independent modal ownership.
        var board=CurrentBoard;OriginalAlertWidget? alert=null;
        alert=new(this,request,result=>{boardAlerts.Remove(alert!);boardAlert=null;board?.OrdinaryDialogResult(request.Id,result);});
        boardAlert=alert;boardAlerts.Add(alert);alert.Present();
    }
    public void RemoveBoardAlert()
    {var alert=boardAlert;boardAlert=null;if(alert is not null){boardAlerts.Remove(alert);alert.RemoveWithoutDismiss();}}
    private void RemoveAllBoardAlerts()
    {foreach(var alert in boardAlerts.AsEnumerable().Reverse().ToArray())alert.RemoveImmediately();boardAlerts.Clear();boardAlert=null;}

    // Original music.xml order values, not elapsed-second offsets. Menu entrance
    // 0x00031308 uses virtual +0x30 with zero fade-in; board 0x0007fcb4 uses
    // virtual +0x28 with the controller's default fade-in.
    public void PlayMenuMusicCue(string cue)
    {blitzMusicContext=blitzMusicRound=keepBlitzEndingMusic=false;if(!keepFinaleMenuMusic)mMusicInterface.PlayMusic(0,MusicOrder(cue),.5f,0f,true);}
    public void PlayBlitzLobbyMusic()
    {
        blitzMusicContext=true;blitzMusicRound=false;
        if(Preferences.BlitzInGameMusic)
            ((OriginalTrackerMusicInterface)mMusicInterface).EnsurePcBlitzMusic(keepBlitzEndingMusic?"Blitz_end":"MainMenu");
        else mMusicInterface.PlayMusic(0,MusicOrder("MUSICOFFSET_MAIN_MENU"),.5f,0f,true);
    }
    public void SetBlitzInGameMusic(bool enabled)
    {
        Preferences.SetBlitzInGameMusic(enabled);
        // Retain only an uninterrupted ending stream. Enabling the option
        // must never reconstruct the fanfare from an old completed board.
        keepBlitzEndingMusic=false;
        if(blitzMusicRound)
        {
            if(enabled)
            {
                bool ended=CurrentBlitzBoard is {} board&&board.Byte(0x11d4)!=0;
                ((OriginalTrackerMusicInterface)mMusicInterface).StartPcBlitzMusic(ended?"MainMenu":"Blitz");
                UpdateBlitzMusic();
            }
            else mMusicInterface.StopMusic(0);
        }
        else if(blitzMusicContext)PlayBlitzLobbyMusic();
    }
    internal void UpdateBlitzMusic()
    {
        if(blitzMusicRound&&CurrentBlitzBoard is {} board)
        {
            var music=(OriginalTrackerMusicInterface)mMusicInterface;
            music.UpdatePcBlitzMusic(board.Score,board.Int(0xd88),board.Byte(0x11d4)!=0);
            keepBlitzEndingMusic|=Preferences.BlitzInGameMusic&&music.PcBlitzSong=="Blitz_end";
        }
    }
    public void PlayMusicCue(string cue)
    {blitzMusicContext=blitzMusicRound=keepBlitzEndingMusic=false;mMusicInterface.PlayMusic(0,MusicOrder(cue),.5f,.1f,true);}
    public void PlayPuzzleFinaleCue()
    {keepFinaleMenuMusic=true;mMusicInterface.PlayMusic(0,MusicOrder("MUSICOFFSET_(finale_name)"),0,0,true);}
    private static int MusicOrder(string cue)=>cue switch
    {
        "MUSICOFFSET_MAIN"=>0x02,"MUSICOFFSET_ACTION" or "MUSICOFFSET_HIGH_SCORES"=>0x7a,
        "MUSICOFFSET_MAIN_MENU"=>0xb6,"MUSICOFFSET_GET_READY"=>0xc5,
        "MUSICOFFSET_LEVEL_CLEAR"=>0xc7,"MUSICOFFSET_LOADING"=>0xc9,
        "MUSICOFFSET_(finale_name)"=>0xd7,_=>throw new ArgumentOutOfRangeException(nameof(cue),cue,"Unknown native music property.")
    };

    public void OpenResourceInspection()
    {
        foreach(var screen in screens)if(screen?.mParent is not null)mWidgetManager.RemoveWidget(screen);
        inspection=new ResourceInspectionWidget();inspection.Resize(0,0,mWidth,mHeight);mWidgetManager.AddWidget(inspection);
    }

    public override bool BackButtonPress()
    {
        if(boardAlerts.Count>0){boardAlerts[^1].Back();return true;}
        if(rareOffer is not null){rareOffer.Back();return true;}
        if(actionSheet is not null){actionSheet.Cancel();return true;}
        if(puzzleScreen?.MapOpen==true){puzzleScreen.CloseGalaxyMap();return true;}
        if(puzzleScreen?.Ending is not null&&interfaceState.State==20){puzzleScreen.LeaveEnding();return true;}
        if(interfaceInputLocked)return true;
        if(screens.OfType<OriginalOptionsWidget>().Any(options=>options.mVisible&&options.BackFromMoreOptions()))return true;
        if(inspection is not null){OpenMainMenu();return true;}
        if(interfaceState.State==3){SetUiState(2);return true;}
        if(interfaceState.State==26){SetUiState(2);return true;}
        if(interfaceState.State is 4 or 5){SetUiState(20);return true;}
        if(interfaceState.State is 6 or 7 or 11 or 30 or 34){NativeHelpScreen.Button(0,interfaceState.State,v=>SetTutorialNeeded(v,false),()=>{},SetUiState);return true;}
        if(interfaceState.State is 12 or 13 or 14){NativeHighScoreScreen.Button(0,interfaceState.State,ShowResetScores,SetUiState);return true;}
        if(interfaceState.State is 29 or 33){OptionsButton(0,interfaceState.State);return true;}
        if(interfaceState.State==32){((OriginalBlitzBoostWidget)screens[20]!).ButtonDepress(10);return true;}
        if(interfaceState.State is 18 or 19){SetUiState(2);return true;}
        if(interfaceState.State is 16 or 17 or 25 or 37){((OriginalBlitzNoticeWidget)screens[interfaceState.State is 16 or 17?interfaceState.State:18]!).ButtonDepress(1002);return true;}
        if(interfaceState.State==20)
        {
            if(selectedMode==MobileGameMode.Blitz)blitzBoardScreen?.Session.ButtonDepress(0,SetUiState);
            else if(selectedMode==MobileGameMode.Puzzle)SetUiState(4);
            else boardScreen?.View.OpenMenu();
            return true;
        }
        WantsToExit = true;
        return true;
    }

    public bool SaveProfile()
    {
        bool saved=profileStore.Write(Profile.SerializeProfile());
        bool blitzSaved=blitzCacheStore.Write(BlitzAccount.Cache);
        Console.WriteLine($"[profile] save success={saved} path={profileStore.FilePath}");
        Console.WriteLine($"[blitz-cache] save success={blitzSaved} path={blitzCacheStore.FilePath}");return saved&&blitzSaved;
    }
    // Native app 0x00036b80: predicate +0x164 gates background board saves.
    public override void AppEnteredBackground()
    {if(puzzleScreen is not null)puzzleScreen.Save();else if(CurrentBoard?.CanPlayChainVoice()==true)boardScreen!.View.SaveCurrentBoard();SaveProfile();base.AppEnteredBackground();}
    public override void AppExit(){base.AppExit();Dispose();}
    public override void Dispose()
    {
        if(disposed)return;disposed=true;
        updateChecker.Dispose();
        MoreGames.Dispose();
        resourceLoading?.Dispose();resourceLoading=null;
        loadingScreen?.Dispose();loadingScreen=null;
        RemoveAllBoardAlerts();
        // Native 0x00036be4 skips a board save only for its results UI state.
        if(boardScreen is not null && boardScreen.Screen.UiState!=22)boardScreen.View.SaveCurrentBoard();
        foreach(var screen in screens)screen?.Dispose();
        // Decoded leaderboard images are account-owned, independently of the
        // row widgets that borrow them. Rebuild0xc2f78 also releases old images.
        foreach(var entry in BlitzAccount.Leaderboard){if(entry.Avatar is Image image)image.Dispose();entry.Avatar=null;}
        secretCodes?.Dispose();BackdropImages.Dispose();MenuBackdrop?.Dispose();MenuBackdrop=null;DisposeMobileMenuBackdrops();SaveProfile();mMusicInterface.Dispose();GemRenderer.Dispose();PcPresentationResources.Dispose();BlitzRareResources.Dispose();AndroidArtwork.Dispose();base.Dispose();
    }
}
