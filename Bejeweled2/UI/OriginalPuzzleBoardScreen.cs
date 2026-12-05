using Microsoft.Xna.Framework;
using System.Text.Json;

namespace Sexy;

// Original PC Puzzle mechanics/controller with the requested mobile HUD.
// The PC Galaxy Map retains its native selection logic in a mobile layout.
public sealed class OriginalPuzzleBoardScreen:OriginalInterfaceWidget,ButtonListener
{
    public PcPuzzleSession Session {get;private set;}=null!;
    public CBoardBej2State Board=>Session.Board;
    public PcPuzzleProgress Progress {get;}
    private readonly JsonDocument galaxy;
    private readonly PcPuzzleButton[] pods;
    private readonly PcPuzzleWarpButton warp;
    private readonly OriginalPuzzleMapButton map;
    private readonly OriginalPodButton menu,undo,hint,showAgain,continueTutorial;
    private readonly OriginalBoardBackdrops backdrops;
    private readonly Image game2;
    private readonly PcPuzzleSprites sprites;
    private OriginalGalaxyMap? galaxyMap;
    public bool MapOpen=>galaxyMap is not null;
    private OriginalPuzzleEnding? ending;
    private OriginalPodButton? endingMenu;
    private int finaleDelay=-1;
    public PcPuzzleEnding? Ending=>ending?.State;
    private readonly ImageFont bombFont;
    private readonly BoardRenderer renderer;
    private readonly NativeBoardIntro intro=new();
    private OriginalBackdropLease? previousIntroBackdrop;
    private readonly PcPuzzleMessages messages;
    private HyperspaceWidget? tunnel;
    private readonly int[] sounds;
    private OriginalActionSheet? sheet;
    private bool tutorial;
    private bool arriving;
    private int hudPlanet=-1;
    private int nameX,nameY;
    private string notice="";
    private int noticeTicks;
    private bool tutorialChoicesShown;
    private bool tutorialArrowReady;
    private int pendingTutorialChoice;
    private bool TutorialChoices=>tutorial&&(Session.Solved||Session.Stuck);
    private JsonElement Planet=>galaxy.RootElement[Progress.Planet];
    private JsonElement Tutorial=>Planet.GetProperty("tutorial");
    private string Root=>"puzzles/Galaxy One/";
    public OriginalPuzzleBoardScreen(OriginalInterfaceHost host):base(host)
    {
        mMouseVisible=true;mClip=false;Progress=PcPuzzleProgress.Load(app.applicationStoragePath);
        // PC constructor0x5ad581 re-enters the first planet after El Sol.
        if(Progress.Planet==16){Progress.Planet=0;Progress.Moon=0;Progress.Board=null;Progress.BoardState=1;}
        galaxy=JsonDocument.Parse(ContentFS.ReadAllBytes(Root+"galaxy.json"));backdrops=new(app){Mode=MobileGameMode.Puzzle};
        game2=app.GetImage("images/Game2",true)??throw new IOException("Missing Game2 spritesheet.");
        bombFont=new(app,"fonts/pc/BombFont.dat");
        if(!bombFont.mFontData.mInitialized)throw new IOException("Missing original PC BombFont.");
        app.GemRenderer.SetPuzzleSprites(game2,bombFont);renderer=new(app.GemRenderer);
        sounds=new[]{"Puzzle_Solved","World_Complete","Warp_Drive_Ready","galaxymapbutton"}.Select(n=>app.mSoundManager.LoadSound("sounds/pc/"+n+".wav")).ToArray();
        if(sounds.Any(s=>s<0))throw new IOException("Missing original PC Puzzle sound.");
        sprites=new PcPuzzleSprites(game2);
        messages=new();
        pods=Enumerable.Range(0,5).Select(i=>new PcPuzzleButton(i,this,sprites)).ToArray();
        foreach(var p in pods)AddWidget(p);
        warp=new(5,this,sprites);map=new(6,this);
        map.HideArtworkForNoFrame=true;
        menu=new(7,this,Res.IMAGE_SMALL_BUTTONS,new(105,0,105,52),Res.IMAGE_SMALL_BUTTON_RING,"MENU",Res.FONT_BUTTON);
        hint=new(9,this,Res.IMAGE_SMALL_BUTTONS,new(0,52,105,52),Res.IMAGE_SMALL_BUTTON_RING,"HINT",Res.FONT_BUTTON);
        undo=new(8,this,Res.IMAGE_SMALL_BUTTONS,new(105,52,105,52),Res.IMAGE_SMALL_BUTTON_RING,"UNDO",Res.FONT_BUTTON);
        menu.HideArtworkForNoFrame=undo.HideArtworkForNoFrame=hint.HideArtworkForNoFrame=true;
        showAgain=new(400,this,Res.IMAGE_SMALL_BUTTONS,new(0,52,105,52),Res.IMAGE_SMALL_BUTTON_RING,"SHOW AGAIN",Res.FONT_BUTTON);
        continueTutorial=new(401,this,Res.IMAGE_SMALL_BUTTONS,new(0,52,105,52),Res.IMAGE_SMALL_BUTTON_RING,"CONTINUE",Res.FONT_BUTTON);
        foreach(Widget b in new Widget[]{warp,map,menu,undo,hint,showAgain,continueTutorial})AddWidget(b);
        // Match the ordinary board's explicit child draw passes, including
        // the opposing HUD/board translations during native pause/resume.
        foreach(var b in mWidgets)b.mWidgetFlagsMod.mRemoveFlags|=4;
        // LoadMoon exchanges the app image pair immediately; retain the menu
        // source first so the circle starts from the image the player saw.
        previousIntroBackdrop=app.RetainDisplayedMenuBackdrop();
        LoadMoon(Progress.Moon,true);
    }
    private void LoadMoon(int moon,bool resume=false,bool forceNormal=false,bool forceTutorial=false,bool fadeIn=false)
    {
        Progress.Moon=moon;notice="";noticeTicks=0;messages.Reset();tutorialChoicesShown=false;tutorialArrowReady=false;pendingTutorialChoice=0;
        if(Progress.Planet>=16){LoadFinal();return;}
        tutorial=!forceNormal&&(forceTutorial||!Progress.TutorialsSeen[Progress.Planet])&&Tutorial.ValueKind!=JsonValueKind.Null;
        string file=tutorial?Tutorial.GetProperty("file").GetString()!:Planet.GetProperty("moons")[moon].GetProperty("file").GetString()!;
        var definition=PcPuzzleDefinition.Read(ContentFS.ReadAllBytes(Root+file));
        var solutionBytes=ContentFS.ReadAllBytes(Root+Path.ChangeExtension(file,".sol"));
        var solution=solutionBytes is null?null:PcPuzzleSolution.Read(solutionBytes);
        Session=new(definition,solution,unchecked((uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds()),NativeRandomSources.Process.Global,
            NativeRandomSources.Process.Libc.Next,app.PlayMusicCue);
        Board.GemShowPercent=fadeIn?0:1;
        // PC0x5a9485 queues the pod; DoUpdate0x5aca79 loads it only once
        // gem opacity reaches zero. The shared native tail supplies both fades.
        Session.ReplacePuzzle=target=>{Progress.Board=null;LoadMoon(target,forceNormal:true,fadeIn:true);};
        Board.ProfilePlayedTicks=app.Profile.PlayedTicks;
        Session.DialogRequested+=request=>app.ShowBoardAlert(request.Body switch
        {
            "Please select the piece indicated under the CLICK HERE arrow."=>request with{Body="Tap the gem indicated by the TAP HERE arrow."},
            "Please click the location indicated by the arrow."=>request with{Body="Tap the location indicated by the TAP HERE arrow."},
            _=>request
        });
        Board.InTutorialMode=tutorial;
        if(tutorial)
        {
            foreach(var move in Tutorial.GetProperty("moves").EnumerateArray())Board.TutorialSteps.Add(new(move.GetProperty("col").GetInt32(),move.GetProperty("row").GetInt32()));
            notice=string.Join("\n",Tutorial.GetProperty("text").EnumerateArray().Select(t=>t.GetString()));noticeTicks=int.MaxValue;
        }
        if(resume&&!tutorial&&Progress.Board is not null)
        {
            try
            {
                Session.Restore(Progress.Board);Board.HintUseCount=Progress.HintsUsed;
                if(Progress.BoardState is 16 or 17)Board.GameState=Progress.BoardState;
                Board.BoardHistory[1].AddRange(Progress.History);Board.BoardHistoryPosition[1]=Progress.HistoryPosition;
            }
            catch(IOException ex)
            {Console.Error.WriteLine("[puzzle-save] "+ex.Message);Progress.Board=null;LoadMoon(moon,false,true);return;}
        }
        Session.Settled+=Completed;
        backdrops.Load(Progress.Planet);backdrops.Exchange();Layout();RefreshButtons();Save();
    }
    private void LoadFinal()
    {
        // PC0x5aac20 final branch initializes EffectOverlay0x5b9071.
        // This is a cinematic destination, with no board/HUD or El Sol label.
        Session=new(new("El Sol","","",new PcPuzzleCell?[64]),null,1,NativeRandomSources.Process.Global,NativeRandomSources.Process.Libc.Next,app.PlayMusicCue);
        // The final destination has no playable board. Suppress the shared
        // mobile tick-two Action cue; PC0x5e13f3 owns the finale schedule.
        Board.MusicEnabled=false;
        Board.GameState=16;notice="";noticeTicks=0;tutorial=false;arriving=false;messages.Reset();
        ending?.Dispose();ending=new(app,Screen.Tick);
        if(endingMenu is null)
        {
            endingMenu=new(500,this,Res.IMAGE_SMALL_BUTTONS,new(0,52,105,52),Res.IMAGE_SMALL_BUTTON_RING,"MAIN MENU",Res.FONT_BUTTON);
            endingMenu.mWidgetFlagsMod.mRemoveFlags|=4;AddWidget(endingMenu);
        }
        backdrops.LoadFile(Root+"puzzleendplanet");backdrops.Exchange();Layout();RefreshButtons();Save();
    }
    private void Completed(bool solved)
    {
        if(tutorial)
        {
            Progress.TutorialsSeen[Progress.Planet]=true;Progress.Board=null;Save();
            // PC falling0x5a9ced tutorial branch creates ids400/401 and
            // retains its instructions. No regular completion title/rating.
            RefreshButtons();return;
        }
        // PC falling0x5a9ced emits the Huge NO MOVES! only outside Puzzle.
        // Puzzle state17 draws the white recovery captions in0x5a2d15.
        if(!solved){messages.Reset();RefreshButtons();Save();return;}
        int index=Progress.Planet*5+Progress.Moon,old=Progress.Ratings[index];
        Progress.Ratings[index]=Math.Max(old,Board.HintUseCount==0?2:1);
        if(old==0){app.Profile.PuzzlesSolved++;app.Profile.DefaultPuzzlesSolved++;}
        int solvedCount=Progress.Ratings.Skip(Progress.Planet*5).Take(5).Count(r=>r>0);
        if(old==0){app.PlaySample(sounds[solvedCount>=5?1:solvedCount>=4?2:0]);messages.ShowCompletion(solvedCount);}
        notice="";noticeTicks=0;RefreshButtons();Save();
    }
    public bool Save()
    {
        if(Session is null)return false;
        if(!tutorial&&Progress.Planet<16)
        {
            bool rollback=Board.GameState is 0 or 2 or 3 or 4 or 5&&Board.BoardHistory[1].Count>0;
            Progress.Board=rollback?Board.BoardHistory[1][0]:Board.SerializeBoardSnapshot();Progress.HintsUsed=Board.HintUseCount;
            Progress.BoardState=rollback?1:Board.GameState;
            Progress.History=Board.BoardHistory[1].Skip(rollback?1:0).Select(b=>(byte[])b.Clone()).ToList();Progress.HistoryPosition=rollback?-1:Board.BoardHistoryPosition[1];
        }
        else Progress.Board=null;
        return Progress.Save(app.applicationStoragePath);
    }
    protected override void SetupLayout(int state,uint role,int direction){SetVisible(true);Resize(0,0,app.mWidth,app.mHeight);Layout(direction);}
    private void Layout(int? direction=null)
    {
        if(Session is null)return;
        if(ending is not null)
        {
            var safe=app.Viewport.SafeBounds;
            endingMenu!.Resize(safe.mX+(safe.mWidth-220)/2,safe.mY+safe.mHeight-57,220,52);
            return;
        }
        Board.NativeAppWidth=app.mWidth;Board.NativeAppHeight=app.mHeight;Board.InputLayoutDirection=direction??(app.IsLandscape()?1:0);Board.BoardHeight=app.mHeight;
        if(app.mWidth<=app.mHeight)
        {
            Board.SpawnOffset100=0;Board.SpawnOffset104=45;
            for(int i=0;i<5;i++)pods[i].Resize(i*40+2,2,37,39);
            warp.Resize(274,2,44,39);map.Resize(205,371,112,36);
            nameX=4;nameY=map.mY+(map.mHeight-Res.FONT_TEXT.GetHeight())/2+Res.FONT_TEXT.GetAscent();
            menu.Resize(2,413,102,58);undo.Resize(109,413,102,58);hint.Resize(216,413,102,58);
            int bottom=app.Viewport.BottomOffset(app.mHeight);
            foreach(var button in new[]{menu,undo,hint})button.Move(button.mX,button.mY+bottom);
        }
        else
        {
            Board.SpawnOffset100=app.mWidth-343;Board.SpawnOffset104=0;
            int left=Board.SpawnOffset100;
            for(int i=0;i<5;i++)pods[i].Resize(3+(i==4?2:i%3)*43,4+i/3*43,39,39);
            warp.Resize(44,44,44,45);map.Resize(3,94,left-12,43);nameX=3;nameY=158;
            menu.Resize(4,169,left-8,50);undo.Resize(4,220,left-8,50);hint.Resize(4,270,left-8,50);
        }
        // PC0x596466 places the choices inside the empty tutorial board.
        // Keep the mobile purple button's native height/spacing.
        showAgain.Resize(Board.SpawnOffset100+60,Board.SpawnOffset104+130,200,52);
        continueTutorial.Resize(Board.SpawnOffset100+60,Board.SpawnOffset104+195,200,52);
    }
    private void RefreshButtons()
    {
        if(ending is not null)
        {
            // Keep the ending control's input capture across updates. Hiding
            // or disabling it temporarily cancels a held mouse/touch press.
            foreach(var child in mWidgets)
                if(child!=endingMenu){child.SetVisible(false);child.SetDisabled(true);}
            endingMenu!.SetVisible(ending.State.Time>=1700);
            endingMenu.Motion.Opacity=ending.State.MenuAlpha/255f;
            endingMenu.SetDisabled(mDisabled||ending.State.MenuAlpha<=0);
            return;
        }
        bool pending=Board.HintRow!=-1;
        bool introLock=mDisabled||Board.FieldB8!=1||pendingTutorialChoice!=0;menu.SetDisabled(introLock);for(int i=0;i<5;i++)
        {pods[i].Selected=!tutorial&&(pending?Board.HintRow:Progress.Moon)==i;pods[i].Solved=Progress.Planet<16&&Progress.Ratings[Progress.Planet*5+i]>0;pods[i].SetDisabled(introLock||pending||Progress.Planet>=16||tutorial);}
        if(TutorialChoices&&!tutorialChoicesShown)
        {
            tutorialChoicesShown=true;
            foreach(var button in new[]{showAgain,continueTutorial})button.FadeIn(0,.2f);
        }
        foreach(var button in new[]{showAgain,continueTutorial})
        {button.SetVisible(TutorialChoices);button.SetDisabled(introLock||!TutorialChoices||button.Motion.Opacity<1f);}
        int solved=Progress.Planet<16?Progress.Ratings.Skip(Progress.Planet*5).Take(5).Count(r=>r>0):5;
        if(hudPlanet!=Progress.Planet)
        {
            hudPlanet=Progress.Planet;warp.Animation.Reset(solved);
            for(int i=0;i<5;i++){pods[i].Animation.Reset(pods[i].Solved);pods[i].Thumbnail=Math.Min(15,Progress.Planet)*5+i;}
        }
        warp.Animation.SetSolvedCount(solved);
        foreach(var pod in pods)pod.Animation.FlashBrightness=warp.Animation.FlashBrightness;
        warp.Unlocked=Progress.WarpReady(Progress.Planet);
        warp.SetDisabled(introLock||pending||Session.Busy||!warp.Unlocked||warp.Animation.Open<.95f);undo.SetDisabled(introLock||pending||tutorial||!Session.CanUndo);
        hint.SetDisabled(introLock||pending||tutorial||Session.Busy||Progress.Planet>=16);
        map.SetDisabled(introLock||pending||tutorial||Session.Busy||Progress.Planet>=16||galaxyMap is not null);
    }
    protected override void BeginEntrance(int state,uint role,int direction)
    {
        foreach(var b in mWidgets)b.SetVisible(false);
        intro.Start(()=>{});SetTransitionDuration(.55f);
    }
    private OriginalInterfaceButton Control(string id)=>id switch
    {"first"=>menu,"second"=>hint,"auxiliary"=>undo,_=>throw new ArgumentOutOfRangeException(nameof(id))};
    private void BeginInterface()
    {
        Layout();foreach(var b in mWidgets)b.SetVisible(true);
        Board.HasAuxiliaryControl=true;Board.AuxiliaryControlVisible=true;undo.ResetTransition();
        // Shared ARM0xf57c/0x624e8, with Undo bound to the auxiliary control.
        Board.BeginInterfaceTransition(new(id=>Control(id).ResetTransition(),(id,d,s,e)=>Control(id).SlideIn(d,s,e),
            id=>Control(id).Update(),(s,e)=>undo.SlideIn(1,s,e),(_,_,_,_)=>{},()=>{},SetVisible));
    }
    protected override void BeginExit(int state,uint role,int direction){Save();SetVisible(false);}
    public override void SetUiState(int state,uint role,int direction)
    {
        if(role==1&&Screen.Role==uint.MaxValue){BeginInterface();Board.Unpause(true);}
        else if(Screen.Role==1&&role==uint.MaxValue)
        {
            Board.HasAuxiliaryControl=true;Board.AuxiliaryControlVisible=true;
            Board.EndInterfaceTransition((id,s,e)=>Control(id).FadeOut(s,e));Board.Pause(true,false);
        }
        base.SetUiState(state,role,direction);
    }
    public override void SetDisabled(bool disabled){base.SetDisabled(disabled);if(Session is not null)RefreshButtons();}
    public override void Update()
    {
        // PC app Update0x5e13f3 counts down only after the old song is silent.
        if(finaleDelay>=0&&app.mMusicInterface is OriginalTrackerMusicInterface{IsSilent:true})
        {if(finaleDelay<1){app.PlayPuzzleFinaleCue();finaleDelay=-1;}else finaleDelay--;}
        base.Update();if(intro.Active)intro.Update(()=>Board.Tick,Session.Update,key=>app.PlaySample(Res.SOUND_MAIN_GAME_START),ReleaseIntroBackdrop,()=>{},BeginInterface,MarkDirty);
        Session.Update();
        if(tutorial&&!tutorialArrowReady&&!intro.Active&&Board.FieldB8==1)
        {
            // The adapted board runs while its mobile entrance is hidden.
            // Begin the original arrow fade when the tutorial becomes visible.
            Board.SelectionFade=Board.SelectionReturnFade=0;tutorialArrowReady=true;
        }
        if(ending is not null){Layout();ending.Update();RefreshButtons();MarkDirty();return;}
        messages.Update(Board);
        app.Profile.PlayedTicks=Board.ProfilePlayedTicks;
        if(arriving&&Board.FieldB8==1){arriving=false;SetDisabled(false);}
        foreach(var sound in Board.SoundEvents)app.PlaySample(Res.Sound(sound.Resource),sound.Pan);
        foreach(var text in Board.BoardTextRequests)if(text.Text=="GO!")messages.ShowGo();
        Board.SoundEvents.Clear();Board.StoppedSounds.Clear();Board.BoardTextRequests.Clear();Board.ScoreEffects.Clear();
        if(noticeTicks>0)noticeTicks--;
        if(pendingTutorialChoice!=0&&Board.PauseCount==0&&showAgain.Motion.Opacity<=0&&continueTutorial.Motion.Opacity<=0)
        {
            int choice=pendingTutorialChoice;Progress.Board=null;
            if(choice==400)LoadMoon(0,forceTutorial:true,fadeIn:true);
            else{LoadMoon(0,forceNormal:true,fadeIn:true);Board.GoAnnounceDelay=75;}
        }
        RefreshButtons();MarkDirty();
    }
    public override void Draw(Graphics g)
    {
        Image image=backdrops.Current(app.IsLandscape());g.SetColorizeImages(false);g.SetDrawMode(0);g.SetColor(Color.White);app.Viewport.DrawBackground(g,image);
        if(ending is not null){ending.Draw(g);DrawWidget(g,endingMenu!);return;}
        if(Board.GameState==9){DrawWarp(g,image);return;}
        if(intro.Active)
        {
            OriginalBoardIntroRenderer.Draw(g,app,intro,Screen.Tick,image,previousIntroBackdrop?.Image);
            return;
        }
        if(Board.FieldB8==3)return; // Native interface has finished leaving.
        DrawPieces(g);
        foreach(var b in new[]{menu,undo,hint})DrawWidget(g,b);
        if(TutorialChoices)foreach(var b in new[]{showAgain,continueTutorial})DrawWidget(g,b,(int)Board.InterfaceCurve.GetOutVal());
        if(Board.FieldB8!=1)return;
        messages.Draw(g,Board,warp.Animation.SolvedCount,Session.Solved,Session.Stuck,Session.HasSolution,tutorial,Progress.Planet>=16);
        if(!arriving&&tutorial&&noticeTicks>0&&!string.IsNullOrEmpty(notice))
            messages.DrawTutorial(g,Board,notice);
        if(!arriving&&tutorial&&tutorialArrowReady)
        {
            // PC Draw0x59df5c at0x5a0861: retain the previous target while
            // +1944 fades out, then draw the next with +1948 fading in.
            DrawTutorialArrow(g,Board.TutorialStep-1,Board.SelectionFade);
            DrawTutorialArrow(g,Board.TutorialStep,Board.SelectionReturnFade);
        }
    }
    private void DrawTutorialArrow(Graphics g,int step,float opacity)
    {
        if(step<0||step>=Board.TutorialSteps.Count||opacity<=0)return;
        var target=Board.TutorialSteps[step];var arrow=Res.IMAGE_HELP_INDICATOR;
        int x=Board.SpawnOffset100+target.X*40,y=Board.SpawnOffset104+target.Y*40;
        // Mobile Shell TAP HERE, global0x2f5ed0,102x74. Center its tip at51,72
        // over the target, preserving the old pointer's12px gem-top overlap.
        g.PushState();g.SetDrawMode(0);g.SetColorizeImages(true);
        try{g.SetColor(new Color(255,255,255,(int)(opacity*255)));g.DrawImage(arrow,x+20-arrow.mWidth/2,y+12-72);}
        finally{g.PopState();}
    }
    private void DrawPieces(Graphics g)
    {
        if(Progress.Planet>=16)
        {
            int offset=(int)Board.InterfaceCurve.GetOutVal();g.PushState();g.Translate(-offset,0);
            try{DrawHud(g);}finally{g.PopState();}return;
        }
        renderer.DrawNormal(g,Board,default,_=>{},DrawHud);renderer.DrawEffects(g,Board);
    }
    private void DrawHud(Graphics g)
    {
        if(ending is not null)return;
        // Fixed native-canvas selector backplates; extra viewport space does
        // not stretch them or change the existing pod/Warp geometry.
        bool portrait=app.mWidth<=app.mHeight;
        g.PushState();
        try
        {
            g.SetDrawMode(0);g.SetColorizeImages(false);
            sprites.Draw(g,portrait?"puzzleButtonsBGPortrait":"puzzleButtonsBGLandscape",
                portrait?new TRect(0,0,320,43):new TRect(0,0,137,95));
        }
        finally{g.PopState();}
        // Same built-in dark outline/shadow layers as Level1 and Options.
        var font=Res.FONT_TEXT;g.SetFont(font);g.SetColor(Color.White);string name=Planet.GetProperty("name").GetString()!;
        g.DrawString(name,nameX,nameY);
        foreach(var b in pods)DrawWidget(g,b);DrawWidget(g,warp);
        DrawWidget(g,map);
    }
    private static void DrawWidget(Graphics g,Widget widget,int offset=0)
    {
        if(!widget.mVisible)return;g.PushState();g.Translate(widget.mX+offset,widget.mY);
        try{widget.Draw(g);}finally{g.PopState();}
    }
    public void ButtonDepress(int id)
    {
        if(ending is not null){if(id==500)LeaveEnding();return;}
        // PC Board ButtonDepress0x5ad347 uses a ButtonListener this+0x88.
        //400 reloads tutorial(-1);401 selects moon0 and schedules GO in75ticks.
        if(id is 400 or 401)
        {
            if(!TutorialChoices||pendingTutorialChoice!=0||showAgain.Motion.Opacity<1f)return;
            // User-requested mobile presentation: finish the shared native
            //20-tick fade before the PC callback replaces the board.
            pendingTutorialChoice=id;
            foreach(var button in new[]{showAgain,continueTutorial})button.FadeOut(0,.2f);
            RefreshButtons();return;
        }
        if(id<5)
        {
            if(Board.HintRow!=-1)return;
            if(id==Progress.Moon){Progress.Board=null;LoadMoon(id,forceNormal:true);}
            else {Board.HintRow=id;Board.HintFadeDelay=0;RefreshButtons();}
            return;
        }
        if(id==5&&Progress.WarpReady(Progress.Planet)){StartWarp();return;}
        if(id==6){OpenGalaxyMap();return;}
        if(id==7){Save();app.SetUiState(4);return;}
        if(id==8){Session.Undo();noticeTicks=0;Save();return;}
        if(id==9)
        {
            if(Session.Solved)return;
            if(Session.Stuck&&Session.HasSolution){Session.UndoToSolvable();Prompt("One or more moves have been undone to make the puzzle solvable again.\n\nPress HINT again if you want help on a move to make from here.","CONTINUE",()=>{});}
            else
            {
                Board.HintUseCount++;
                if(Session.HintMoves().Length>0)Prompt("This puzzle is solvable from this point.\nDo you want a hint on a move to make?","SHOW HINT",()=>Session.ShowHint(),true);
                else if(Session.HasSolution)Prompt("Do you want to UNDO to the last point the puzzle could be solved from?","UNDO",()=>Session.UndoToSolvable(),true);
                else Prompt("There are no hints available for this puzzle.","OK",()=>{});
            }
            Save();
        }
    }
    private void Prompt(string text,string choice,Action accepted,bool cancel=false)
    {
        if(sheet is not null)return;
        sheet=new(app,new[]{(1002,choice)},cancel?(1003,"CANCEL"):null,result=>{sheet=null;if(result==1002)accepted();Save();},text);
        sheet.Present();
    }
    public void CloseGalaxyMap()=>galaxyMap?.Close();
    private void OpenGalaxyMap()
    {
        if(galaxyMap is not null||tutorial||Session.Busy||Progress.Planet>=16)return;
        Save();app.PlaySample(sounds[3]);
        galaxyMap=new(app,galaxy.RootElement,sprites,Progress,selected=>
        {
            galaxyMap=null;
            // PC DoUpdate0x5ab4d7 state23: same puzzle resumes unchanged;
            // another moon on this planet loads directly; another planet
            // initializes the ordinary whirlpool before loading its puzzle.
            if(selected is {} index&&index!=Progress.Planet*5+Progress.Moon)
            {
                if(index/5==Progress.Planet){Progress.Board=null;LoadMoon(index%5,forceNormal:true,fadeIn:true);}
                else StartWarp(index/5,index%5);
            }
            RefreshButtons();
        });
        galaxyMap.Present();RefreshButtons();
    }
    private void StartWarp(int? planet=null,int moon=0)
    {
        int next=planet??Progress.Planet+1;
        if(next==16)
        {
            // PC0x59d20d schedules MUSIC_FINALE_DELAY500 while preparing
            // the last warp. PC FadeOut's0.003 per100Hz tick is seconds here.
            app.mMusicInterface.StopMusic(1f/(.003f*100));finaleDelay=500;
        }
        if(next<16)backdrops.Load(next);else backdrops.LoadFile("puzzles/Galaxy One/puzzleendplanet");
        Session.WhirlpoolUpdate=()=>Board.UpdateWhirlpool(new(RemoveTunnel,()=>
        {
            tunnel=new(Board,()=>backdrops.Current(app.IsLandscape()),()=>app.PlaySample(Res.SOUND_WHIRLPOOL_END),true){mZOrder=mZOrder};
            app.mWidgetManager.AddWidget(tunnel);return tunnel.State;
        },backdrops.Exchange,()=>{},()=>
        {
            Progress.Planet=next;Progress.Moon=moon;Progress.Board=null;LoadMoon(moon);
            if(next<16)
            {
                // Match mobile PrepareNextLevel0x69d5c: ordinary modes
                // start the shared interface slide, not rotating state12.
                // Keep input locked until the native interface is ready.
                BeginInterface();arriving=true;SetDisabled(true);
            }
            else SetDisabled(false);
        }));
        Board.InitializeLevelCompleteTransition();foreach(var b in mWidgets)b.SetVisible(false);SetDisabled(true);
    }
    private void RemoveTunnel(){if(tunnel is null)return;app.mWidgetManager.RemoveWidget(tunnel);tunnel.Dispose();tunnel=null;}
    private void DrawWarp(Graphics g,Image backdrop)
    {
        renderer.DrawWhirlpool(g,Board,default,backdrop,_=>{},backgroundDrawn:true);renderer.DrawEffects(g,Board);
        BoardRenderer.FinishDraw(Board,()=>app.PlaySample(Res.SOUND_WHIRLPOOL_START));
    }
    public void LeaveEnding(){finaleDelay=-1;Save();app.ReturnToMainMenu();}
    public override void MouseDown(int x,int y,int clicks){if(ending is null&&!mDisabled&&Board.FieldB8==1)Session.MouseDown(x,y,clicks,app.Preferences.SmartSelection);}
    public override void MouseDrag(int x,int y){if(ending is null&&!mDisabled&&Board.FieldB8==1)Session.MouseDrag(x,y,app.Preferences.SmartSelection);}
    public override void MouseUp(int x,int y,int clicks)=>Session.MouseUp();
    public void ButtonPress(int id)=>app.PlaySample(Res.SOUND_CLICK);
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}public void ButtonMouseEnter(int id){}public void ButtonMouseLeave(int id){}public void ButtonMouseMove(int id,int x,int y){}
    private void ReleaseIntroBackdrop(){previousIntroBackdrop?.Dispose();previousIntroBackdrop=null;}
    public override void Dispose(){Save();ending?.Dispose();ReleaseIntroBackdrop();if(galaxyMap is not null){app.mWidgetManager.RemoveBaseModal(galaxyMap);app.mWidgetManager.RemoveWidget(galaxyMap);app.ModalClose();galaxyMap.Dispose();galaxyMap=null;}RemoveTunnel();foreach(var sound in sounds)app.mSoundManager.ReleaseSound((uint)sound);app.GemRenderer.SetPuzzleSprites(null);warp.Dispose();messages.Dispose();bombFont.Dispose();foreach(var layer in bombFont.mFontData.mFontLayerList)layer.mImage.Dispose();game2.Dispose();backdrops.Dispose();galaxy.Dispose();foreach(var b in mWidgets.ToArray())RemoveWidget(b);base.Dispose();}
}
