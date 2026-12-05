using Microsoft.Xna.Framework;
using System.Text.Json;

namespace Sexy;

// MonoGame/widget ownership for the translated CBoardBej2. Original layout,
// mechanics and interpolation remain in Core; this class binds their services.
public sealed class OriginalBoardView : Widget,ButtonListener
{
    private readonly Bejeweled2App app;
    private CBoardBej2Session? session;
    public PcCognitoState? Cognito {get;private set;}
    private Image? specialSprites;
    private ImageFont? bombFont;
    private OriginalActionSheet? cognitoSheet;
    private MobileGameMode mode;
    private string? boundary;
    private readonly BoardUpdateCadence cadence=new();
    private NativePlayerStatistics profile=>app.Profile;
    private NativeAppStatistics statistics=>app.Statistics;
    private readonly OriginalGameSaveStore saves;
    private readonly OriginalBoardBackdrops backdrops;
    private readonly BoardRenderer renderer;
    private readonly OriginalPodButton menu,hint,undo,reset,again,finish;
    private readonly OriginalPodPauseButton timer;
    private readonly OriginalInterfaceButton[] controls;
    private readonly OriginalBoardAnnouncement announcement=new();
    private HyperspaceWidget? hyperspace;
    public CBoardBej2State? Board=>session?.Board;
    public Image? CurrentBackdrop=>Board is {} b?backdrops.Current(b.NativeAppWidth>b.NativeAppHeight):null;

    public OriginalBoardView(Bejeweled2App app)
    {
        this.app=app;mClip=false;saves=app.Saves;backdrops=new(app);renderer=new(app.GemRenderer);
        // CBoardBej2 constructor 0x00085cf4: PodSmallButton cells 1 and 3.
        menu=new(0,this,Res.IMAGE_SMALL_BUTTONS,new(105,0,105,52),Res.IMAGE_SMALL_BUTTON_RING,"MENU",Res.FONT_BUTTON);
        hint=new(1,this,Res.IMAGE_SMALL_BUTTONS,new(0,52,105,52),Res.IMAGE_SMALL_BUTTON_RING,"HINT",Res.FONT_BUTTON);
        timer=new(3,this,()=>Board?.TimerControlPaused==true);
        undo=new(2,this,Res.IMAGE_SMALL_BUTTONS,new(105,52,105,52),Res.IMAGE_SMALL_BUTTON_RING,"UNDO",Res.FONT_BUTTON);
        reset=new(400,this,Res.IMAGE_SMALL_BUTTONS,new(0,52,105,52),Res.IMAGE_SMALL_BUTTON_RING,"RESET PUZZLE",Res.FONT_BUTTON);
        again=new(401,this,Res.IMAGE_SMALL_BUTTONS,new(0,52,105,52),Res.IMAGE_SMALL_BUTTON_RING,"PLAY AGAIN",Res.FONT_BUTTON);
        finish=new(402,this,Res.IMAGE_SMALL_BUTTONS,new(0,52,105,52),Res.IMAGE_SMALL_BUTTON_RING,"MAIN MENU",Res.FONT_BUTTON);
        controls=[menu,hint,timer,undo,reset,again,finish];
        foreach(var extra in new[]{undo,reset,again,finish})extra.SetVisible(false);
        foreach(var button in Controls)
        {
            if(button is OriginalPodButton pod)pod.HideArtworkForNoFrame=true;
            AddWidget(button);
            // Native root 0x73348 disables framework child drawing; transition
            // passes explicitly draw these same child widgets via 0x61360.
            button.mWidgetFlagsMod.mRemoveFlags|=4;
        }
    }
    private OriginalInterfaceButton[] Controls=>controls;
    private OriginalInterfaceButton Control(string id)=>id switch{"first"=>menu,"second"=>hint,"timer"=>timer,_=>throw new ArgumentOutOfRangeException(nameof(id))};
    private static NativeUiWidget Geometry(Widget widget)=>new(()=>new(widget.mX,widget.mY,widget.mWidth,widget.mHeight),
        r=>widget.Resize(r.X,r.Y,r.Width,r.Height),widget.Move);

    public void LayoutBoard(int direction)
    {
        if(Board is not {} board)return;
        board.LayoutInterface(app.mWidth,app.mHeight,direction,Res.IMAGE_BAR_HORZ.mHeight,Res.IMAGE_BAR_VERT.mWidth,
            new(SetVisible,(w,h)=>Resize(0,0,w,h),Geometry(menu),Geometry(hint),board.HasTimerControl?Geometry(timer):null,null,
                timer.SetVisible,id=>Control(id).ResetTransition()));
        if(!board.HasTimerControl)timer.SetVisible(false);
        if(board.CognitoMode)
        {
            if(direction==0)
            {
                int y=menu.mY+menu.mHeight/2;
                menu.Resize(0,y-26,105,52);undo.Resize(107,y-26,105,52);hint.Resize(215,y-26,105,52);
            }
            else
            {
                int x=menu.mX;menu.Move(x,110);undo.Resize(x,180,120,52);hint.Move(x,250);
            }
            int boardX=board.SpawnOffset100,boardY=board.SpawnOffset104;
            reset.Resize(boardX+30,boardY+210,260,52);again.Resize(boardX+30,boardY+210,260,52);finish.Resize(boardX+30,boardY+265,260,52);
            UpdateCognitoControls();
        }
        if(direction==0)
        {
            int bottom=app.Viewport.BottomOffset(app.mHeight);
            foreach(var button in new[]{menu,hint})button.Move(button.mX,button.mY+bottom);
            if(board.TimerControlVisible)timer.Move(timer.mX,timer.mY+bottom);
            if(board.CognitoMode)undo.Move(undo.mX,undo.mY+bottom);
        }
    }
    public void BeginInterface()
    {
        if(Board is not {} board)return;
        // Re-layout restores target positions before rebuilding interrupted keys.
        LayoutBoard(board.InputLayoutDirection);
        board.BeginInterfaceTransition(new(id=>Control(id).ResetTransition(),(id,d,s,e)=>Control(id).SlideIn(d,s,e),
            id=>Control(id).Update(),(_,_)=>{},(_,_,_,_)=>{},()=>{},SetVisible));
        if(board.CognitoMode)
        {
            undo.ResetTransition();
            undo.SlideIn(1,board.InputLayoutDirection==0?.2f:0,board.InputLayoutDirection==0?.7f:.5f);
        }
        EnableControls();
    }
    public void EndInterface(){Board?.EndInterfaceTransition((id,s,e)=>Control(id).FadeOut(s,e));if(Cognito is not null)undo.FadeOut(0,.25f);}
    private void EnableControls()
    {foreach(var button in Controls)button.SetDisabled(mDisabled || Board?.FieldB8!=1);}
    public override void SetDisabled(bool disabled){base.SetDisabled(disabled);EnableControls();}

    public void StartBoard(MobileGameMode selected,bool resume)
    {
        CloseBoard();
        RemoveHyperspace();announcement.Reset();mode=selected;boundary=null;
        // CBoardBej2 ctor0x86008 calls time(0); its local MT is seeded from
        // that32-bit Unix-second word. Global MT0x2f644c is process-owned.
        uint seed=unchecked((uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        var board=CBoardBej2State.CreateNativeBoard(mode,seed,NativeRandomSources.Process.Global);
        board.BackdropCount=board.CognitoMode?5:backdrops.SelectedCount;
        backdrops.Mode=mode;
        if(board.LegacyScoreVariant||board.CognitoMode)
        {
            specialSprites=app.GetImage("images/Game2",true)??throw new IOException("Missing Game2 special gems.");
            bombFont=new(app,"fonts/pc/BombFont.dat");app.GemRenderer.SetPuzzleSprites(specialSprites,bombFont);
        }
        if(board.CognitoMode)
        {
            using var galaxy=JsonDocument.Parse(ContentFS.ReadAllBytes("puzzles/Galaxy One/galaxy.json"));
            string[] files=galaxy.RootElement.EnumerateArray().SelectMany(p=>p.GetProperty("moons").EnumerateArray()).Select(p=>p.GetProperty("file").GetString()!).ToArray();
            string PathFor(int i)=>"puzzles/Galaxy One/"+files[i];
            Cognito=new(board,files.Length,i=>PcPuzzleDefinition.Read(ContentFS.ReadAllBytes(PathFor(i))),
                i=>ContentFS.ReadAllBytes(Path.ChangeExtension(PathFor(i),".sol")) is {} bytes?PcPuzzleSolution.Read(bytes):null,
                app.PlayMusicCue,resume?saves.Read(mode):null);
        }
        board.ProfilePlayedTicks=profile.PlayedTicks;board.RecordTutorialSeen=profile.DisableTutorial;
        board.TutorialFlags=profile.TutorialDisableFlags;
        board.HasTimerControl=board.TimedMode;board.TimerControlVisible=board.TimedMode;
        Font scoreFont=Res.FONT_FLOAT_POINTS;
        Action NoPresentation=()=>{};
        LevelCompleteWidgetState CreateHyperspace()
        {
            RemoveHyperspace();hyperspace=new(board,()=>backdrops.Current(board.NativeAppWidth>board.NativeAppHeight),
                ()=>app.PlaySample(Res.SOUND_WHIRLPOOL_END),true);
            // Native CreateHyperspace0x62c68 copies the board's z-order+0x44
            // before AddWidget. Equal z-order places the tunnel after the board;
            // its Draw0x2ee80 blends additively until Loading, then opaquely.
            hyperspace.mZOrder=mParent.mZOrder;
            app.mWidgetManager.AddWidget(hyperspace);return hyperspace.State;
        }
        void NextLevel(byte suppressInterface=0)
        {
            if(Cognito is {} puzzle){puzzle.AdvanceLevel();EnableControls();if(suppressInterface==0)BeginInterface();SaveCurrentBoard();}
            else board.PrepareNextLevel(BoardTuning.Original,suppressInterface,
                new(EnableControls,BeginInterface,()=>board.SaveGame(bytes=>saves.Write(app.SelectedMode,bytes))));
        }
        void Stop(string reason){boundary=reason;Console.WriteLine($"[board] unfinished destination: {reason}");}
        var services=new BoardSessionServices
        {
            // Native GetDialog0x15c744 checks the separate app dialog map;
            // custom Alert/Dialogoid widgets do not register in that map.
            Entry=new(()=>false,_=>{},NoPresentation,EnableControls,board.UpdateBackground,()=>board.Tick=unchecked(board.Tick+1)),
            BeforeGameplay=new(()=>backdrops.Load(board.BackdropNumber),backdrops.Exchange,NoPresentation,app.RemoveBoardAlert,
                app.ShowBoardAlert,app.PlayMusicCue),
            Whirlpool=new(RemoveHyperspace,CreateHyperspace,backdrops.Exchange,()=>backdrops.Load(board.BackdropNumber),()=>NextLevel()),
            SystemRandom=NativeRandomSources.Process.Libc.Next,
            MeasureScoreText=text=>new(scoreFont.StringWidth(text),scoreFont.GetAscent(),scoreFont.GetHeight()),
            ScoreFontAscent=scoreFont.GetAscent(),ShowHint=()=>{if(Cognito is {} puzzle)puzzle.Hint();else board.ShowHint(_=>{});},
            FirstControlBusy=()=>menu.Motion.Busy,SecondControlBusy=()=>hint.Motion.Busy,
            BeginLevelComplete=()=>board.BeginLevelCompleteTransition(new(true,_=>{},_=>{},RemoveHyperspace,
                (id,visible)=>Control(id).SetVisible(visible),NoPresentation)),
            FinalizeProfile=()=>board.FinalizeStatistics(profile,statistics,(int)app.SelectedMode),
            UpdateSpecialTutorials=()=>board.UpdateSpecialTutorials(app.ShowBoardAlert),CompleteHint=NoPresentation,
            ShowUndoDialog=()=>Stop("Undo dialog is not ported yet."),EnableControls=EnableControls,
            ShowResults=app.ShowGameOver,
            AlternateGameOverDestination=()=>Stop("Game-over destination is not ported yet."),
            SetTransitionImageAlpha=_=>{},DisposeTransitionImage=NoPresentation,ShowDialog=app.ShowBoardAlert,
            PuzzleSettled=()=>
            {
                Cognito!.Settled();UpdateCognitoControls();
                if(Cognito.Complete&&!board.StatisticsFinalized)
                {int state=board.GameState;board.GameState=6;board.FinalizeStatistics(profile,statistics,(int)mode);board.GameState=state;app.SaveProfile();}
                SaveCurrentBoard();
            }
        };
        session=new(board,cadence,services);timer.SetVisible(board.TimedMode);
        if(Cognito is {} cognito)cognito.BeginWarp=()=>services.BeginLevelComplete();
        if(resume&&Cognito is null)
        {
            bool loaded=board.ResumeGameSave(saves.Read(mode),new(score=>profile.FindHighScorePosition((int)mode,score),
                position=>statistics.HighScorePosition=position,NextLevel));
            Console.WriteLine($"[board] resume loaded={loaded}");
        }
        if(board.NeedsInitialBackdrop)
            backdrops.PrepareInitial(board.BackdropNumber==-1?board.LevelNumber%board.BackdropCount:board.BackdropNumber);
        Console.WriteLine($"[board] started {mode} seed={seed} resume={resume}");MarkDirty();
    }
    public void OpenMenu()
    {
        if(Board is not {} board || board.FieldB8==4)return;
        session!.MouseUp();if(board.GameState!=18)SaveCurrentBoard();
        app.SetUiState(4); // Native ButtonDepress 0x000817a4, id 0.
    }
    public bool SaveCurrentBoard()
    {
        if(Board is not {} board)return false;
        var saveMode=app.SelectedMode; // Native filename 0x11338 reads the app's current mode.
        if(Cognito is {} puzzle)return saves.Write(saveMode,puzzle.Save());
        bool attempted=false;bool saved=board.SaveGame(bytes=>{attempted=true;return saves.Write(saveMode,bytes);});
        Console.WriteLine($"[board] save success={saved} attempted={attempted} mode={saveMode} score={board.Score} path={saves.PathFor(saveMode)}");return saved;
    }
    public void CloseBoard()
    {
        if(Board is {} board){board.RecordRetirement(profile,(int)app.SelectedMode);board.FinalizeStatistics(profile,statistics,(int)app.SelectedMode);profile.PlayedTicks=board.ProfilePlayedTicks;}
        RemoveHyperspace();session=null;Cognito=null;boundary=null;
        if(specialSprites is not null)
        {
            app.GemRenderer.SetPuzzleSprites(null);specialSprites.Dispose();specialSprites=null;
            bombFont?.Dispose();if(bombFont is not null)foreach(var layer in bombFont.mFontData.mFontLayerList)layer.mImage.Dispose();bombFont=null;
        }
        foreach(var extra in new[]{undo,reset,again,finish})extra.SetVisible(false);MarkDirty();
    }
    private void RemoveHyperspace()
    {
        if(hyperspace is null)return;
        app.mWidgetManager.RemoveWidget(hyperspace);hyperspace.Dispose();hyperspace=null;
    }
    public override void Dispose(){CloseBoard();announcement.Dispose();backdrops.Dispose();base.Dispose();}
    public override void Update()
    {
        base.Update();
        UpdateSession();
    }
    public void UpdateSession()
    {
        if(session is {} active && boundary is null)
        {
            int previousScore=active.Board.Score,previousState=active.Board.GameState;active.Update();
            profile.PlayedTicks=active.Board.ProfilePlayedTicks;
            if(DebugScript.Active && (previousScore!=active.Board.Score || previousState!=active.Board.GameState))
                Console.WriteLine($"[board] tick={active.Board.Tick} state={previousState}->{active.Board.GameState} score={previousScore}->{active.Board.Score}");
            foreach(var sound in active.Board.SoundEvents)app.PlaySample(Res.Sound(sound.Resource),sound.Pan);
            active.Board.SoundEvents.Clear();active.Board.StoppedSounds.Clear();
            foreach(var text in active.Board.BoardTextRequests)announcement.Show(text);
            active.Board.BoardTextRequests.Clear();active.Board.ScoreEffects.Clear();
            active.Board.DialogRequests.Clear(); // Requests were presented synchronously at their native call sites.
            announcement.Update(active.Board);
            if(Cognito is not null)UpdateCognitoControls();
        }
        MarkDirty();
    }
    public void ButtonDepress(int id)
    {
        if(Board is not {} board || board.FieldB8==4)return;
        if(id==0)OpenMenu();
        else if(id==1)
        {
            if(Cognito is null)board.ShowHint(_=>{});
            else if(Cognito.Board.HintUseCount>0)CognitoHint();
            else if(cognitoSheet is null)
            {
                cognitoSheet=new(app,new[]{(1000,"GET HINT")},(1003,"CANCEL"),result=>
                {cognitoSheet=null;if(result==1000)CognitoHint();},
                    "You will not score any points for this puzzle if you get any hints.\n\nAre you sure you want a hint?");cognitoSheet.Present();
            }
        }
        else if(id==2)Cognito?.Undo();
        else if(id==400)Cognito?.ResetPuzzle();
        else if(id==401)app.StartFreshBoard();
        else if(id==402)app.ReturnToMainMenu();
        else if(id==3){if(board.PauseCount<1)board.Pause(true,false);else board.Unpause(true);}
    }
    public void ButtonPress(int id)=>app.PlaySample(Res.SOUND_CLICK); // Native 0x00061414.
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}
    public void ButtonMouseEnter(int id){}
    public void ButtonMouseLeave(int id){}
    public void ButtonMouseMove(int id,int x,int y){}
    public override void MouseDown(int x,int y,int clicks){if(!mDisabled && boundary is null)session?.MouseDown(x,y,clicks,app.Preferences.SmartSelection);}
    public override void MouseDrag(int x,int y){if(!mDisabled && boundary is null)session?.MouseDrag(x,y,app.Preferences.SmartSelection);}
    public override void MouseUp(int x,int y,int clicks)=>session?.MouseUp();

    public override void Draw(Graphics g)
    {
        if(Board is not {} board)return;
        var p=board.ProgressRect;var progress=new TRect(p.X,p.Y,p.Width,p.Height);
        Image backdrop=backdrops.Current(board.NativeAppWidth>board.NativeAppHeight);
        g.PushState();
        if(app.Viewport.Expanded&&board.GameState is 9 or 12&&!app.SecretCodes.ReplacesTransitionBackdrop)app.Viewport.DrawBackground(g,backdrop);
        if(board.GameState==9)renderer.DrawWhirlpool(g,board,progress,backdrop,DrawControls);
        else if(board.GameState==12)renderer.DrawDropping(g,board,progress,context=>app.Viewport.DrawBackground(context,backdrop),DrawControls);
        else renderer.DrawNormal(g,board,progress,context=>{context.SetColorizeImages(false);app.Viewport.DrawBackground(context,backdrop);});
        renderer.DrawEffects(g,board);DrawPause(g,board);
        BoardRenderer.FinishDraw(board,()=>app.PlaySample(Res.SOUND_WHIRLPOOL_START));
        g.PopState();
        if(board.GameState!=9 && board.GameState!=12)DrawControls(g);
        // ARM0x1e3f0 (0x1eab4): the overlay redraws the foreground alone
        // after root Draw0x73248 intentionally omits it while+a4 is set.
        // Without this second pass, the original game-over physics continue
        // updating invisible gems instead of showing their exit animation.
        if(board.FieldA4&&(board.PauseCount!=board.VisiblePauseCount||board.PauseCount==0))
            renderer.DrawBoard(g,board,progress,true,false);
        announcement.Draw(g,board);
        if(Cognito is {} puzzle&&board.FieldB8==1&&board.PauseCount==0)
        {
            g.SetFont(Res.FONT_TEXT);g.SetColor(Color.White);
            string text=puzzle.Complete?$"Cognito Mode Complete\n{puzzle.Solved} out of {puzzle.Total} puzzles\nsolved without hints.":
                board.GameState==17?"No more moves can be made.\nUse UNDO, HINT or RESET PUZZLE.":board.HintUseCount>0?"No points for this puzzle.":"";
            int y=board.SpawnOffset104+85;foreach(string line in text.Split('\n'))
            {g.DrawString(line,board.SpawnOffset100+160-Res.FONT_TEXT.StringWidth(line)/2,y);y+=Res.FONT_TEXT.GetLineSpacing();}
        }
    }
    private void UpdateCognitoControls()
    {
        if(Cognito is not {} puzzle||Board is not {} board)return;
        bool active=board.FieldB8==1&&board.GameState is 1 or 17;
        undo.SetVisible(!puzzle.Complete&&board.GameState!=9);undo.SetDisabled(!active||!puzzle.Puzzle.CanUndo);
        reset.SetVisible(board.GameState==17);reset.SetDisabled(!active);
        again.SetVisible(puzzle.Complete);finish.SetVisible(puzzle.Complete);
        hint.SetVisible(!puzzle.Complete&&board.GameState!=9);menu.SetVisible(!puzzle.Complete&&board.GameState!=9);
    }
    private void CognitoHint()
    {
        if(Cognito is {} puzzle&&!puzzle.Hint())app.ShowBoardAlert(new(27,"There are no hints available for this puzzle.",1002,"OK","No Hints"));
    }
    private void DrawControls(Graphics g)
    {
        foreach(var button in Controls)if(button.mVisible)
        {g.PushState();g.Translate(button.mX,button.mY);button.Draw(g);g.PopState();}
    }
    // Visible timed pause text from root Draw 0x00073348 (0x00073a00).
    private static void DrawPause(Graphics g,CBoardBej2State board)
    {
        if(board.PauseFade>=1f || board.AppDialogCount!=0 || board.FieldB8!=1 || !board.TimedMode)return;
        g.SetFont(Res.FONT_BUTTON);g.SetColor(new Color(255,255,255,(int)((1.0-board.PauseFade)*255.0)));
        int x=unchecked(board.SpawnOffset100+board.BoardInputWidth/2),y=unchecked(board.SpawnOffset104-10+board.BoardInputHeight/2);
        g.DrawString("GAME PAUSED",x-Res.FONT_BUTTON.StringWidth("GAME PAUSED")/2,y-Res.FONT_BUTTON.GetHeight()/2);
        g.DrawString("TAP TO CONTINUE!",x-Res.FONT_BUTTON.StringWidth("TAP TO CONTINUE!")/2,y+Res.FONT_BUTTON.GetHeight());
    }
}
