using Microsoft.Xna.Framework;

namespace Sexy;

// Original OptionsDialog 0x000174e0; screen layout/transitions are translated
// in Core. Port settings use an internal page without changing native roles.
public sealed class OriginalOptionsWidget : OriginalInterfaceWidget,ButtonListener,EditListener
{
    private readonly NativeOptionsScreen model=new();
    private readonly Dictionary<NativeOptionsPart,Widget> parts=[];
    private readonly Dictionary<NativeOptionsPart,NativeUiWidget> geometry=[];
    private readonly NativeOptionsTransitionCalls transitions;
    private readonly OriginalOptionsSlider sound,music;
    private readonly OriginalOptionsCheckbox hint;
    private readonly OriginalOptionsCheckbox smartSelection;
    private readonly OriginalLabelWidget smartSelectionLabel;
    private readonly OriginalOptionsCheckbox pcHypercube,slowHyperspace;
    private readonly OriginalLabelWidget pcHypercubeLabel,slowHyperspaceLabel;
    private readonly OriginalOptionsCheckbox pcBackgrounds,iosGraphics;
    private readonly OriginalLabelWidget pcBackgroundsLabel,iosGraphicsLabel;
    private readonly OriginalOptionsCheckbox checkForUpdates;
    private readonly OriginalLabelWidget checkForUpdatesLabel;
    private readonly OriginalLabelWidget musicLabel,hintLabel,version;
    private readonly NativeOptionsLayoutCalls layout;
    private readonly bool blitzStyle;
    private readonly OriginalLabelWidget? boostLabel;
    private readonly OriginalOptionsCheckbox? boost;
    private readonly OriginalFancyTextWidget? description;
    private readonly NativeBlitzOptionsLayoutCalls? blitzLayout;
    private readonly OriginalLabelWidget inGameMusicLabel;
    private readonly OriginalOptionsCheckbox inGameMusic;
    public bool MoreOptionsOpen {get;private set;}
    private bool? pendingPage;
    private int pageChangeTick;
    private readonly OriginalLabelWidget? secretLabel;
    private readonly SecretCodeEdit? secretEdit;
    // flag1 in base constructor0x174e0 leaves controls to subclass0x100d48.
    public OriginalOptionsWidget(OriginalInterfaceHost host,bool blitzStyle=false):base(host)
    {
        this.blitzStyle=blitzStyle;
        version=new("Bejeweled 2 Enhanced v"+GithubUpdateChecker.VersionText,Res.FONT_TINY_TEXT){Justification=1};version.SizeToFit();Add(NativeOptionsPart.Version,version);
        AddButton(NativeOptionsPart.Back,0,1,"BACK");AddButton(NativeOptionsPart.Quit,1,4,"QUIT");
        AddButton(NativeOptionsPart.Help,2,3,"HELP");if(!blitzStyle)AddButton(NativeOptionsPart.Scores,4,2,"SCORES");
        AddButton(NativeOptionsPart.Restart,5,0,"RESTART");AddButton(NativeOptionsPart.Legal,3,blitzStyle?2:0,"MORE OPTIONS");
        int sliderHeight=blitzStyle?Res.IMAGE_BLITZ_SLIDER.mHeight:Res.IMAGE_SLIDER_BALL_RING.mHeight;
        Image check=blitzStyle?Res.IMAGE_BLITZ_CHECK_MARK:Res.IMAGE_SLIDER_BALL_RING;
        sound=new(6,SliderChanged,blitzStyle);sound.Resize(0,0,0,sliderHeight);Add(NativeOptionsPart.SoundSlider,sound);
        music=new(7,SliderChanged,blitzStyle);music.Resize(0,0,0,sliderHeight);Add(NativeOptionsPart.MusicSlider,music);
        hint=new(8,CheckboxChanged,blitzStyle);hint.Resize(0,0,check.mWidth,check.mHeight);Add(NativeOptionsPart.HintSwitch,hint);
        var soundLabel=Label("Sound FX");Add(NativeOptionsPart.SoundLabel,soundLabel);
        musicLabel=Label("Game Music (off)");Add(NativeOptionsPart.MusicLabel,musicLabel);
        hintLabel=Label("Auto Hint");Add(NativeOptionsPart.HintLabel,hintLabel);
        smartSelectionLabel=Label("Smart Selection");AddWidget(smartSelectionLabel);
        smartSelection=new(10,CheckboxChanged,blitzStyle);smartSelection.Resize(0,0,check.mWidth,check.mHeight);AddWidget(smartSelection);
        pcHypercubeLabel=Label("PC Hypercube");AddWidget(pcHypercubeLabel);
        pcHypercube=new(11,CheckboxChanged,blitzStyle);AddWidget(pcHypercube);
        slowHyperspaceLabel=Label("Slow Hyperspace");AddWidget(slowHyperspaceLabel);
        slowHyperspace=new(16,CheckboxChanged,blitzStyle);AddWidget(slowHyperspace);
        pcBackgroundsLabel=Label("PC Backgrounds");AddWidget(pcBackgroundsLabel);
        pcBackgrounds=new(14,CheckboxChanged,blitzStyle);AddWidget(pcBackgrounds);
        iosGraphicsLabel=Label("Low Quality Graphics");AddWidget(iosGraphicsLabel);
        iosGraphics=new(15,CheckboxChanged,blitzStyle);AddWidget(iosGraphics);
        checkForUpdatesLabel=Label("Check for Updates");AddWidget(checkForUpdatesLabel);
        checkForUpdates=new(13,CheckboxChanged,blitzStyle);AddWidget(checkForUpdates);
        inGameMusicLabel=Label("Blitz Music");AddWidget(inGameMusicLabel);
        inGameMusic=new(12,CheckboxChanged,blitzStyle);AddWidget(inGameMusic);
        if(!blitzStyle)
        {
            secretLabel=Label("Secret Codes");AddWidget(secretLabel);secretLabel.SetVisible(false);
            secretEdit=new(17,this,()=>secretLabel.Motion.Opacity){mMaxChars=32,mKeyboardType=6,mAutoCapitalization=0,mBorderStyle=0};
            secretEdit.SetFont(Res.FONT_TEXT);
            if(secretEdit.mFont is ImageFont font)foreach(var layer in font.mActiveLayerList)layer.mSolidColor=Color.Black;
            secretEdit.SetVisible(false);AddWidget(secretEdit);
        }
        transitions=new(p=>parts[p].mVisible,
            (p,d,s,e)=>TransitionButton(p).SlideIn(d,s,e),(p,d,s,e)=>((OriginalInterfaceControl)parts[p]).SlideIn(d,s,e),
            (p,s,e)=>TransitionButton(p).FadeOut(s,e),(p,s,e)=>((OriginalInterfaceControl)parts[p]).FadeOut(s,e),version.FadeIn,SetTransitionDuration,parts.ContainsKey);
        layout=new(p=>geometry[p],SetVisible,(w,h)=>Resize(0,0,w,h),app.GetMusicVolume,app.GetSfxVolume,
            (p,value)=>((OriginalOptionsSlider)parts[p]).SetValue(value),SetMusicLabel,app.TutorialNeeded,
            value=>hint.Checked=value,()=>version.SetColor(0,Color.White),Res.FONT_TEXT.StringWidth,hintLabel.SizeToFit,
            (p,visible)=>parts[p].SetVisible(visible),()=>parts[NativeOptionsPart.Restart].Layout(0x5003,parts[NativeOptionsPart.Scores]));
        if(blitzStyle)
        {
            description=new(Res.FONT_TINY_TEXT);AddWidget(description);
            boostLabel=Label(NativeBlitzOptionsScreen.BoostLabel);AddWidget(boostLabel);
            boost=new(9,CheckboxChanged,true);boost.Resize(0,0,check.mWidth,check.mHeight);AddWidget(boost);
            blitzLayout=new(layout,Geometry(boostLabel),Geometry(boost),Geometry(description),boostLabel.SizeToFit,
                value=>boost.Checked=value,check.mWidth,check.mHeight,Res.FONT_TINY_TEXT.GetLineSpacing(),ComposeDescription);
        }
    }
    private OriginalLabelWidget Label(string text)
    {var label=new OriginalLabelWidget(text,Res.FONT_TEXT);label.SetColor(0,Color.White);label.SizeToFit();return label;}
    private OriginalInterfaceButton TransitionButton(NativeOptionsPart part)
    {
        // Native transition timings belong to the original layout slots.
        if(!blitzStyle)part=part switch{NativeOptionsPart.Legal=>NativeOptionsPart.Scores,NativeOptionsPart.Scores=>NativeOptionsPart.Legal,_=>part};
        return (OriginalInterfaceButton)parts[part];
    }
    private void AddButton(NativeOptionsPart part,int id,int cell,string label)
    {
        Image image=blitzStyle?Res.IMAGE_BLITZ_OPTION_BUTTON:Res.IMAGE_SMALL_BUTTONS;
        TRect source=blitzStyle?image.GetCelRect(0):new(cell%3*105,cell/3*52,105,52);
        Image ring=blitzStyle?Res.IMAGE_BLITZ_OPTION_BORDER:Res.IMAGE_SMALL_BUTTON_RING;
        Add(part,part==NativeOptionsPart.Legal?new MoreOptionsButton(id,this,image,source,ring,blitzStyle):
            new OriginalPodButton(id,this,image,source,ring,label,Res.FONT_BUTTON));
    }
    private sealed class MoreOptionsButton(int id,ButtonListener listener,Image image,TRect source,Image ring,bool fitPortrait)
        :OriginalPodButton(id,listener,image,source,ring,"MORE OPTIONS",Res.FONT_BUTTON)
    {
        protected override void DrawLabel(Graphics g)
        {
            // Ordinary portrait keeps full-size text; Blitz's paired pause
            // buttons need fitting in either orientation.
            if(!fitPortrait&&mParent.mWidth<=mParent.mHeight){base.DrawLabel(g);return;}
            int width=mFont.StringWidth(mLabel);float scale=Math.Min(1,(geometry.PillFrame.Width-20f)/width);
            if(scale>=1){base.DrawLabel(g);return;}
            float x=geometry.PillFrame.X+(geometry.PillFrame.Width-width*scale)*.5f;
            float y=geometry.PillFrame.Y+(mNormalRect.mHeight-1+mFont.GetAscent()*scale*(5f/6))*.5f;
            var matrix=Matrix.CreateTranslation(-g.mTransX,-g.mTransY,0)*Matrix.CreateScale(scale,scale,1)*
                Matrix.CreateTranslation(g.mTransX+x,g.mTransY+y,0);
            OriginalGalaxyMap.DrawTransformed(g,matrix,()=>{g.SetFont(mFont);g.DrawString(mLabel,0,0);});
        }
    }
    private static NativeUiWidget Geometry(Widget w)=>new(()=>new(w.mX,w.mY,w.mWidth,w.mHeight),r=>w.Resize(r.X,r.Y,r.Width,r.Height),w.Move);
    private void ComposeDescription()
    {
        var text=new NativeFancyText{Width=description!.mWidth,Height=description.mHeight};text.Clear();
        text.Font=OriginalFancyTextWidget.Metrics(0,Res.FONT_TINY_TEXT);text.Alignment=-1;text.Color=new(255,255,255,255);
        text.AddWrappedText(NativeBlitzOptionsScreen.Description,0);text.NewLine(0);text.ComposeFinish(1);description.Composition=text;
    }
    private void Add(NativeOptionsPart part,Widget widget)
    {
        parts[part]=widget;AddWidget(widget);
        geometry[part]=new(()=>new(widget.mX,widget.mY,widget.mWidth,widget.mHeight),r=>widget.Resize(r.X,r.Y,r.Width,r.Height),widget.Move);
    }
    private (OriginalLabelWidget Label,OriginalOptionsCheckbox Check)[] AddedOptions()=>
        [(pcHypercubeLabel,pcHypercube),(slowHyperspaceLabel,slowHyperspace),(blitzStyle?smartSelectionLabel:inGameMusicLabel,blitzStyle?smartSelection:inGameMusic),
            (pcBackgroundsLabel,pcBackgrounds),(iosGraphicsLabel,iosGraphics),(checkForUpdatesLabel,checkForUpdates)];
    protected override void SetupLayout(int state,uint role,int direction)
    {
        CloseCodeInput();secretEdit?.SetVisible(false);secretLabel?.SetVisible(false);
        // Layout is rebuilt from native frames on every page/orientation change.
        foreach(var widget in parts.Values)widget.SetVisible(true);
        smartSelection.SetVisible(blitzStyle?MoreOptionsOpen:!MoreOptionsOpen);smartSelectionLabel.SetVisible(blitzStyle?MoreOptionsOpen:!MoreOptionsOpen);
        inGameMusic.SetVisible(blitzStyle?!MoreOptionsOpen:MoreOptionsOpen);inGameMusicLabel.SetVisible(blitzStyle?!MoreOptionsOpen:MoreOptionsOpen);
        boost?.SetVisible(!MoreOptionsOpen);boostLabel?.SetVisible(!MoreOptionsOpen);description?.SetVisible(!MoreOptionsOpen);
        foreach(var (label,checkbox) in AddedOptions())
        {label.SetVisible(MoreOptionsOpen);checkbox.SetVisible(MoreOptionsOpen);label.SizeToFit();}
        pcHypercube.Checked=app.Preferences.PcHypercube;slowHyperspace.Checked=app.Preferences.SlowHyperspace;inGameMusic.Checked=app.Preferences.BlitzInGameMusic;
        pcBackgrounds.Checked=app.Preferences.PcBackgrounds;iosGraphics.Checked=app.Preferences.IosGraphics;
        checkForUpdates.Checked=app.Preferences.CheckForUpdates;smartSelection.Checked=app.Preferences.SmartSelection;
        if(!blitzStyle)
        {
            int full=Res.IMAGE_SLIDER_BALL_RING.mHeight,height=direction==1?24:full;
            smartSelectionLabel!.SizeToFit();
            foreach(var checkbox in new[]{hint,smartSelection})
            {checkbox.ImageScale=height/(float)full;checkbox.Resize(0,0,(int)(Res.IMAGE_SLIDER_BALL_RING.mWidth*checkbox.ImageScale),height);}
        }
        if(blitzStyle)NativeBlitzOptionsScreen.Layout(state,(int)app.SelectedMode,direction,app.mWidth,app.mHeight,app.mMusicEnabled,app.Profile.BoostAutoRenew,blitzLayout!);
        else NativeOptionsScreen.Layout(state,(int)app.SelectedMode,direction,app.mWidth,app.mHeight,app.mMusicEnabled,layout);
        if(!blitzStyle)
        {
            smartSelection.Checked=app.Preferences.SmartSelection;
            int labelWidth=Math.Max(hintLabel.mWidth,Res.FONT_TEXT.StringWidth(smartSelectionLabel!.Text)+10);
            // Two rows restore the original Smart Selection layout. Compact
            // only if native portrait rings cannot fit above the button row.
            if(direction!=1)
            {
                int top=Math.Min(hint.mY,hintLabel.mY),full=Res.IMAGE_SLIDER_BALL_RING.mHeight;
                int bottom=parts[NativeOptionsPart.Scores].mY+app.Viewport.BottomOffset(app.mHeight)-app.Viewport.TopOffset-4;
                int height=Math.Min(full,Math.Max(hintLabel.mHeight,(bottom-top)/2));
                foreach(var checkbox in new[]{hint,smartSelection})
                {checkbox.ImageScale=height/(float)full;checkbox.Resize(checkbox.mX,checkbox.mY,app.mWidth-20-labelWidth,height);}
                hintLabel.Move(hintLabel.mX,top+(height-hintLabel.mHeight)/2);hint.Move(hint.mX,top);
            }
            hintLabel.Resize(hintLabel.mX,hintLabel.mY,labelWidth,hintLabel.mHeight);
            hint.Resize(hintLabel.mX+labelWidth,hint.mY,app.mWidth-20-labelWidth,hint.mHeight);
            var row=new NativeSourceRect(10,Math.Max(hint.mY+hint.mHeight,hintLabel.mY+hintLabel.mHeight),app.mWidth-20,0);
            NativeUiLayout.Row(Geometry(smartSelectionLabel),labelWidth,Geometry(smartSelection),ref row);
        }
        if(!blitzStyle)
        {
            // More Options uses the wide Scores slot; the user prefers its
            // blue pill, with yellow Scores in the previous Legal slot.
            var more=parts[NativeOptionsPart.Legal];var scores=parts[NativeOptionsPart.Scores];
            var moreFrame=new TRect(more.mX,more.mY,more.mWidth,more.mHeight);
            more.Resize(scores.mX,scores.mY,scores.mWidth,scores.mHeight);
            scores.Resize(moreFrame.mX,moreFrame.mY,moreFrame.mWidth,moreFrame.mHeight);
        }
        else LayoutBlitzMusic(state,direction);
        foreach(var widget in mWidgets)
        {
            bool bottom=widget is ButtonWidget||ReferenceEquals(widget,version)&&direction==1;
            widget.Move(widget.mX,widget.mY+(bottom?app.Viewport.BottomOffset(app.mHeight):app.Viewport.TopOffset));
        }
        if(MoreOptionsOpen)LayoutMoreOptions(direction);
    }
    private bool IsBlitzRoundOptions(int state)=>blitzStyle&&NativeOptionsScreen.IsBlitz(state,(int)app.SelectedMode);
    private void LayoutBlitzMusic(int state,int direction)
    {
        if(IsBlitzRoundOptions(state))
        {
            music.SetVisible(true);musicLabel.SetVisible(true);
            SwapFrames(musicLabel,parts[NativeOptionsPart.SoundLabel]);SwapFrames(music,sound);
            int shift=20-musicLabel.mY;
            foreach(var widget in new Widget[]{musicLabel,music,parts[NativeOptionsPart.SoundLabel],sound})
                widget.Move(widget.mX,widget.mY+shift);
        }
        // Keep Blitz Music directly under Auto Hint on the native page.
        // Portrait makes room above the unchanged bottom button stack.
        if(direction!=1)
        {
            hint.Move(hint.mX,hint.mY-10);hintLabel.Move(hintLabel.mX,hintLabel.mY-10);
            boost!.Move(boost.mX,boost.mY+30);boostLabel!.Move(boostLabel.mX,boostLabel.mY+30);
            description!.Move(description.mX,description.mY+30);
        }
        Image box=Res.IMAGE_BLITZ_CHECK_BOX;int y=hint.mY+40;
        inGameMusic.Resize(hint.mX,y,box.mWidth,box.mHeight);
        inGameMusicLabel.Move(10,y+(box.mHeight-inGameMusicLabel.mHeight)/2);
    }
    private static void SwapFrames(Widget first,Widget second)
    {
        var frame=new TRect(first.mX,first.mY,first.mWidth,first.mHeight);
        first.Resize(second.mX,second.mY,second.mWidth,second.mHeight);
        second.Resize(frame.mX,frame.mY,frame.mWidth,frame.mHeight);
    }
    private void LayoutMoreOptions(int direction)
    {
        SetVisible(true);Resize(0,0,app.mWidth,app.mHeight);
        foreach(var widget in parts.Values)widget.SetVisible(false);
        var back=parts[NativeOptionsPart.Back];back.SetVisible(true);version.SetVisible(true);
        version.Move(app.mWidth-version.mWidth,20+app.Viewport.TopOffset);
        // Retain the parent's native Back frame, including in-game pairing
        // and safe-area offsets. This is the same control on both pages.
        Image image=blitzStyle?Res.IMAGE_BLITZ_CHECK_BOX:Res.IMAGE_SLIDER_BALL_RING;
        var options=AddedOptions();int labelWidth=options.Max(option=>Res.FONT_TEXT.StringWidth(option.Label.Text))+10;
        int rowHeight=blitzStyle?Math.Max(40,image.mHeight):image.mHeight;
        int columns=direction==1?2:1,columnWidth=(app.mWidth-20)/columns;
        int optionsTop=60+app.Viewport.TopOffset;
        bool codes=!blitzStyle;
        if(codes)
        {
            int fieldHeight=28,labelHeight=secretLabel!.mHeight;
            secretLabel.Resize(20,optionsTop,app.mWidth-40,labelHeight);secretLabel.Justification=0;secretLabel.SetVisible(true);
            secretEdit!.Resize(20,secretLabel.mY+labelHeight+2,app.mWidth-40,fieldHeight);secretEdit.SetVisible(true);
            optionsTop=secretEdit.mY+fieldHeight+10;
            int available=back.mY-5-optionsTop,rows=(options.Length+columns-1)/columns;
            rowHeight=Math.Min(rowHeight,Math.Max(24,available/rows));
        }
        for(int i=0;i<options.Length;i++)
        {
            var (label,checkbox)=options[i];
            checkbox.ImageScale=Math.Min(1,rowHeight/(float)image.mHeight);checkbox.Resize(0,0,(int)(image.mWidth*checkbox.ImageScale),(int)(image.mHeight*checkbox.ImageScale));
            var row=new NativeSourceRect(10+i%columns*columnWidth,optionsTop+i/columns*rowHeight,columnWidth,0);
            NativeUiLayout.Row(Geometry(label),labelWidth,Geometry(checkbox),ref row);
        }
    }
    private void ChangePage(bool more)
    {
        if(mDisabled||MoreOptionsOpen==more)return;
        CloseCodeInput();
        pendingPage=more;pageChangeTick=Screen.Tick+25;
        SetDisabled(true);Screen.TransitionActive=true;
        FadePage(false);
        SetTransitionDuration(.5f);
        // Internal navigation keeps the shared Back and dimmer steady.
        model.Alpha.Clear();model.Alpha.SetKey(0,1,false,true);
    }
    private void FadePage(bool entering)
    {
        foreach(var widget in mWidgets)
        {
            if(!widget.mVisible||ReferenceEquals(widget,parts[NativeOptionsPart.Back]))continue;
            if(widget is OriginalInterfaceButton button){if(entering)button.FadeIn(0,.25f);else button.FadeOut(0,.25f);}
            else if(widget is OriginalInterfaceControl control){if(entering)control.FadeIn(0,.25f);else control.FadeOut(0,.25f);}
        }
    }
    public bool BackFromMoreOptions()
    {if(!MoreOptionsOpen)return false;ChangePage(false);return true;}
    protected override void BeginEntrance(int state,uint role,int direction)
    {
        if(MoreOptionsOpen)
        {
            model.Alpha.Clear();model.Alpha.SetKey(0,1,false,true);
            var back=(OriginalInterfaceButton)parts[NativeOptionsPart.Back];back.ResetTransition();back.Motion.Opacity=1;
            FadePage(true);SetTransitionDuration(.5f);return;
        }
        if(blitzStyle)NativeBlitzOptionsScreen.Enter(model,state,(int)app.SelectedMode,direction,transitions,(id,d,s,e)=>Extra(id).SlideIn(d,s,e));
        else model.Enter(state,(int)app.SelectedMode,direction,transitions);
        if(IsBlitzRoundOptions(state))
        {
            musicLabel.SlideIn(direction==1?1:2,direction==1?0:.125f,direction==1?.6f:.625f);
            music.SlideIn(direction==1?0:2,direction==1?0:.125f,direction==1?.6f:.625f);
        }
        if(blitzStyle)
        {inGameMusicLabel.SlideIn(direction==1?1:2,.035f,direction==1?.6f:.5f);inGameMusic.SlideIn(direction==1?1:2,.035f,direction==1?.6f:.5f);}
        else
        {
            smartSelectionLabel!.SlideIn(direction==1?1:2,direction==1?.4f:.075f,direction==1?.6f:.575f);
            smartSelection.SlideIn(direction==1?1:2,direction==1?0:.075f,direction==1?.6f:.575f);
        }
    }
    protected override void BeginExit(int state,uint role,int direction)
    {
        CloseCodeInput();secretLabel?.FadeOut(0,.25f);
        if(MoreOptionsOpen)
        {
            ((OriginalInterfaceButton)parts[NativeOptionsPart.Back]).FadeOut(0,.25f);version.FadeOut(0,.25f);
            foreach(var (label,checkbox) in AddedOptions()){label.FadeOut(0,.25f);checkbox.FadeOut(0,.25f);}
            model.Alpha.Clear();model.Alpha.SetKey(0,1,false,true);model.Alpha.SetKey(25,0,false,true);
            SetTransitionDuration(.25f);return;
        }
        if(blitzStyle)NativeBlitzOptionsScreen.Exit(model,state,(int)app.SelectedMode,transitions,(id,s,e)=>Extra(id).FadeOut(s,e));
        else model.Exit(state,(int)app.SelectedMode,transitions);
        if(IsBlitzRoundOptions(state)){musicLabel.FadeOut(0,.25f);music.FadeOut(0,.25f);}
        if(blitzStyle){inGameMusicLabel.FadeOut(0,.25f);inGameMusic.FadeOut(0,.25f);}
        else{smartSelectionLabel.FadeOut(0,.25f);smartSelection.FadeOut(0,.25f);}
    }
    private OriginalInterfaceControl Extra(int id)=>id switch{0=>description!,1=>boostLabel!,2=>boost!,_=>throw new ArgumentOutOfRangeException(nameof(id))};
    public override void Update()
    {
        base.Update();
        if(secretEdit is not null)secretEdit.mMoving=mDisabled||Screen.TransitionActive;
        if(pendingPage is {} more&&Screen.Tick>=pageChangeTick)
        {
            pendingPage=null;MoreOptionsOpen=more;
            SetupLayout(Screen.UiState,Screen.Role,Screen.LayoutDirection);FadePage(true);
        }
        model.UpdateAlpha(Screen.Tick,Screen.TransitionStartTick,Screen.TransitionEndTick);MarkDirty();
    }
    public override void Draw(Graphics g)
    {g.SetColorizeImages(true);g.SetColor(new Color(0,0,0,(int)(model.OverlayAlpha*148f)));g.FillRect(app.DisplayRect);base.Draw(g);g.SetColorizeImages(false);}
    private void SetMusicLabel(bool enabled){musicLabel.Text=enabled?"Game Music":"Game Music (off)";musicLabel.MarkDirty();}
    // Original SliderVal 0x00013dc0, including the profile assignments.
    private void SliderChanged(int id,double value)
    {
        if(id==6){app.SetSfxVolume(value);app.Profile.SfxVolume=value;if(!sound.State.Dragging)app.PlaySample(Res.SOUND_CLICK);}
        else if(id==7)
        {
            if(value>.01 && !app.mMusicEnabled)app.EnableTrackerMusic(true);
            else if(value<.01 && app.mMusicEnabled)app.EnableTrackerMusic(false);
            app.Profile.PlayUserMusic=app.mMusicEnabled?0:1;
            SetMusicLabel(app.mMusicEnabled);app.SetMusicVolume(value);app.Profile.MusicVolume=value;
        }
    }
    private void CheckboxChanged(int id,bool value)
    {app.PlaySample(Res.SOUND_CLICK);if(id==8)app.SetTutorialNeeded(6,value);else if(id==9)app.Profile.BoostAutoRenew=value;else if(id==10)app.Preferences.SetSmartSelection(value);else if(id==11)app.Preferences.SetPcHypercube(value);else if(id==12)app.SetBlitzInGameMusic(value);else if(id==13)app.SetCheckForUpdates(value);else if(id==14)app.SetPcBackgrounds(value);else if(id==15)app.SetIosGraphics(value);else if(id==16)app.Preferences.SetSlowHyperspace(value);}
    public void ButtonDepress(int id)
    {
        if(id==3){ChangePage(true);return;}
        if(id==0&&BackFromMoreOptions())return;
        app.OptionsButton(id,Screen.UiState);
    }
    public void ButtonPress(int id)=>app.PlaySample(Res.SOUND_CLICK);
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}
    public void ButtonMouseEnter(int id){}
    public void ButtonMouseLeave(int id){}
    public void ButtonMouseMove(int id,int x,int y){}
    private void CloseCodeInput()
    {if(secretEdit?.mHasFocus==true)app.mWidgetManager.SetFocus(null);}
    public void EditWidgetText(int id,string text)
    {
        secretEdit!.SetText("");CloseCodeInput();
        if(string.IsNullOrWhiteSpace(text))return;
        if(!app.ApplySecretCode(text))app.ShowBoardAlert(new(27,"That secret code is not recognized.",1002,"OK","Invalid Code"));
    }
    public bool AllowChar(int id,char value)=>!char.IsControl(value);
    public bool AllowText(int id,string text)=>true;
    public bool AllowClear(int id)=>true;
    private sealed class SecretCodeEdit(int id,EditListener listener,Func<float> opacity):EditWidget(id,listener)
    {
        public override void Draw(Graphics g)
        {
            int a=(int)(Math.Clamp(opacity(),0,1)*255);
            SetColor(0,new Color(255,255,255,a));SetColor(1,new Color(160,160,160,a));
            SetColor(2,new Color(0,0,0,a));SetColor(3,new Color(0,0,0,a));
            if(a>0)base.Draw(g);
        }
    }
}
