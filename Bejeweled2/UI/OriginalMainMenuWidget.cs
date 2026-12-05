using System.Text.Json;

namespace Sexy;

// iOS MainMenu construction 0x00031794 and its already translated native
// layout/transition/button functions. App destinations remain app-owned.
public sealed class OriginalMainMenuWidget : OriginalInterfaceWidget,ButtonListener
{
    private readonly OriginalSparklyLogoWidget logo;
    private readonly OriginalInterfaceButton[] buttons;
    private readonly OriginalBadgePodButton popcap;
    private readonly NativeMainMenuTransitionCalls transitions;
    private readonly Func<int,bool> tutorialNeeded;
    private readonly NativeMainMenuActionCalls actions;
    private readonly Image puzzleButtonAtlas;
    private readonly Dictionary<string,TRect> secretLabels=[];
    private readonly OriginalSecretToggleButton secretToggle;
    private readonly int secretSound;
    public bool SecretMenu {get;private set;}
    private static readonly int[] ModeOrder=[0,1,6,2,3];
    public OriginalMainMenuWidget(OriginalInterfaceHost host,Func<int,bool> tutorialNeeded,
        Action<string> requestMusic,NativeMainMenuActionCalls actions):base(host)
    {
        this.tutorialNeeded=tutorialNeeded;this.actions=actions;
        logo=new(app.GemRenderer);logo.Resize(0,0,Res.IMAGE_MAINMENU_LOGO.mWidth,Res.IMAGE_MAINMENU_LOGO.mHeight);AddWidget(logo);
        buttons=new OriginalInterfaceButton[7];
        for(int id=0;id<3;id++)
            buttons[id]=new OriginalMainMenuModeButton(id,this,id,NativeMainMenu.ModeLabels[id]);
        // Native logged-in pill0x56bb0 uses the ordinary fourth cel. The port
        // omits identity overlays rather than drawing the Facebook-connect art.
        buttons[3]=new OriginalMainMenuModeButton(3,this,3,"BLITZ");
        popcap=new OriginalBadgePodButton(4,this);buttons[4]=popcap;
        buttons[5]=new OriginalPodIconButton(5,this,Res.IMAGE_OPTIONS_BUTTON);
        buttons[6]=new OriginalMainMenuModeButton(6,this,0,"PUZZLE");
        puzzleButtonAtlas=app.GetImage("images/Game2",true)??throw new IOException("Missing Game2 menu artwork.");
        foreach(var button in buttons)AddWidget(button);
        using(var regions=JsonDocument.Parse(ContentFS.ReadAllBytes("images/Game2.json")))
        {
            var pill=regions.RootElement.GetProperty("puzzleButtonIos");
            var iosPill=new Image(puzzleButtonAtlas,pill[0].GetInt32(),pill[1].GetInt32(),265,123)
                {ArtworkOverride=AndroidArtwork.PuzzleButton};
            ((OriginalMainMenuModeButton)buttons[6]).SetArtwork(iosPill,new(0,0,265,123));
            foreach(string name in new[]{"Twilight","Hyper","Cognito","Finity","Original"})
            {var r=regions.RootElement.GetProperty("secret"+name);secretLabels[name]=new(r[0].GetInt32(),r[1].GetInt32(),r[2].GetInt32(),r[3].GetInt32());}
        }
        secretToggle=new(7,this);AddWidget(secretToggle);
        secretSound=app.mSoundManager.LoadSound("sounds/pc/mystery.wav");if(secretSound<0)throw new IOException("Missing original PC mystery sound.");
        transitions=new(logo.SlideIn,(id,dir,start,end)=>buttons[id].SlideIn(dir,start,end),logo.FadeOut,
            (id,start,end)=>buttons[id].FadeOut(start,end),SetTransitionDuration,requestMusic);
    }
    public override void SetUiState(int state,uint role,int direction)
    {
        // Host menu policy: every arrival starts with the regular modes,
        // including returns from a retained menu behind another screen.
        if(role==1)SetSecretMenu(false);
        base.SetUiState(state,role,direction);
    }
    protected override void SetupLayout(int state,uint role,int direction)
    {
        foreach(int id in ModeOrder)((OriginalMainMenuModeButton)buttons[id]).SetPresentation(1,265,123);
        NativeMainMenu.Layout(app.mWidth,app.mHeight,direction,new(
        SetVisible,(width,height)=>Resize(0,0,width,height),logo.SetLayout,popcap.SetBadge,logo.Move,
        (id,x,y)=>buttons[id].CenterAt(x,y),tutorialNeeded));
        if(app.Viewport.Expanded)logo.Move(logo.mX,logo.mY+app.Viewport.TopOffset);
        var safe=app.Viewport.SafeBounds;
        buttons[4].CenterAt(safe.mX+(direction==1?40:37),safe.mY+safe.mHeight-(direction==1?37:33));
        buttons[5].CenterAt(safe.mX+safe.mWidth-(direction==1?38:33),safe.mY+safe.mHeight-(direction==1?37:33));
        if(direction==0)
        {
            // Original portrait pitch0x31000 is84. Fit the complete group,
            // preserving its proportions; tall phones retain native size.
            const float pitch=84;
            float top=logo.mY+logo.mHeight+5;
            // Original last mode center385 plus half of the88px ring leaves51.
            float bottom=safe.mY+safe.mHeight-51;
            float height=4*pitch+Res.IMAGE_MAINMENU_BUTTON_RING.mHeight;
            float available=Math.Max(1,bottom-top);
            float scale=Math.Min(1f,Math.Min(available/height,Math.Max(1,safe.mWidth-20)/(float)Res.IMAGE_MAINMENU_BUTTON_RING.mWidth));
            float first=top+(available-height*scale)*.5f+Res.IMAGE_MAINMENU_BUTTON_RING.mHeight*scale*.5f;
            float toggleHalf=Res.IMAGE_SMALL_BUTTON_RING.mHeight*.5f;
            float toggleY=first+4*pitch*scale+Res.IMAGE_MAINMENU_BUTTON_RING.mHeight*scale*.5f+4+toggleHalf;
            // Keep the native mode sizes/pitch. On the shortest portrait
            // canvas, use the small gap below the logo and the rings' clear
            // margins so the toggle can move up without touching Blitz.
            float lift=Math.Min(10,Math.Max(0,toggleY+toggleHalf-(safe.mY+safe.mHeight)));
            first-=lift;toggleY=Math.Min(toggleY-lift,safe.mY+safe.mHeight-toggleHalf);
            for(int i=0;i<ModeOrder.Length;i++)
            {
                var button=(OriginalMainMenuModeButton)buttons[ModeOrder[i]];
                button.SetPresentation(scale,265*scale,pitch*scale);
                button.CenterAt(safe.mX+safe.mWidth/2,(int)Math.Round(first+i*pitch*scale));
            }
            secretToggle.SetPresentation(1);
            secretToggle.CenterAt(safe.mX+safe.mWidth/2,(int)Math.Round(toggleY));
        }
        else
        {
            // Requested two columns/two rows, with Blitz centered below.
            // Preserve the original236px column/82px row pitch when it fits.
            float scale=Math.Min(1f,safe.mWidth/(float)(236+Res.IMAGE_MAINMENU_BUTTON_RING.mWidth));
            float first=112+app.Viewport.TopOffset;
            float last=safe.mY+safe.mHeight-Res.IMAGE_MAINMENU_BUTTON_RING.mHeight*scale*.5f;
            float pitch=Math.Min(82*scale,Math.Max(1,(last-first)*.5f));
            int cx=safe.mX+safe.mWidth/2,dx=(int)Math.Round(118*scale);
            foreach(int id in ModeOrder)((OriginalMainMenuModeButton)buttons[id]).SetPresentation(scale,236*scale,pitch);
            buttons[0].CenterAt(cx-dx,(int)first);buttons[1].CenterAt(cx+dx,(int)first);
            buttons[6].CenterAt(cx-dx,(int)Math.Round(first+pitch));buttons[2].CenterAt(cx+dx,(int)Math.Round(first+pitch));
            secretToggle.SetPresentation(scale);
            float gap=8*scale,blitzWidth=Res.IMAGE_MAINMENU_BUTTON_RING.mWidth*scale;
            float rowLeft=cx-(secretToggle.mWidth+gap+blitzWidth)*.5f;
            secretToggle.CenterAt((int)Math.Round(rowLeft+secretToggle.mWidth*.5f),(int)Math.Round(first+pitch*2));
            buttons[3].CenterAt((int)Math.Round(rowLeft+secretToggle.mWidth+gap+blitzWidth*.5f),(int)Math.Round(first+pitch*2));
        }
    }
    protected override void BeginEntrance(int state,uint role,int direction)
    {
        // Adapt the original four-mode entrance to the current five-mode
        // layout, retaining native interpolation, logo and corner controls.
        NativeMainMenu.Enter(direction,transitions with
        {
            SlideControl=(id,side,start,end)=>
            {
                if(id<4)
                {
                    if(direction==0)
                    {start=Array.IndexOf(ModeOrder,id)*.075f;end=start+.5f;}
                    else if(id==1){side=0;start=.075f;end=.575f;}
                    else if(id==2){start=.125f;end=.625f;}
                    else if(id==3){side=3;start=.25f;end=.7f;}
                }
                buttons[id].SlideIn(side,start,end);
            }
        });
        buttons[6].SlideIn(direction==1?1:3,direction==1?.125f:.15f,direction==1?.625f:.65f);
        secretToggle.SlideIn(3,direction==1?.25f:.375f,direction==1?.7f:.825f);
    }
    protected override void BeginExit(int state,uint role,int direction){NativeMainMenu.Exit(transitions);buttons[6].FadeOut(0,.25f);secretToggle.FadeOut(0,.25f);}
    public override void Draw(Graphics g)
    {
        g.SetColorizeImages(true);base.Draw(g);g.SetColorizeImages(false); // Native 0x00030e0c.
    }
    public void ButtonDepress(int id)
    {
        if(id==7)
        {
            SetSecretMenu(!SecretMenu);
            // PC MainMenu::ButtonDepress0x5c8933 plays FAIRY_DUST0x679dd0
            // only after enabling the alternate set. Press0x5c88fe clicks both.
            if(SecretMenu)app.PlaySample(secretSound);
            return;
        }
        if(SecretMenu&&ModeOrder.Contains(id))
        {app.OpenSecretMode(id switch{0=>MobileGameMode.Twilight,1=>MobileGameMode.Hyper,6=>MobileGameMode.Cognito,2=>MobileGameMode.Finity,_=>MobileGameMode.Original});return;}
        if(id==6)app.OpenPuzzle();else NativeMainMenu.ButtonDepress(id,actions);
    }
    private void SetSecretMenu(bool enabled)
    {
        if(SecretMenu==enabled)return;
        SecretMenu=enabled;
        foreach(var entry in new[]{(0,"Twilight","CLASSIC"),(1,"Hyper","ACTION"),(6,"Cognito","PUZZLE"),(2,"Finity","ENDLESS"),(3,"Original","BLITZ")})
        {
            var button=(OriginalMainMenuModeButton)buttons[entry.Item1];
            bool art=SecretMenu&&secretLabels.TryGetValue(entry.Item2,out _);
            button.SetLabel(SecretMenu?entry.Item2.ToUpperInvariant():entry.Item3,art?puzzleButtonAtlas:null,art?secretLabels[entry.Item2]:default);
        }
        MarkDirty();
    }
    public void ButtonPress(int id)=>app.PlaySample(Res.SOUND_CLICK); // Native 0x00030dec.
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}
    public void ButtonMouseEnter(int id){}
    public void ButtonMouseLeave(int id){}
    public void ButtonMouseMove(int id,int x,int y){}
    public override void Dispose(){app.mSoundManager.ReleaseSound((uint)secretSound);puzzleButtonAtlas.Dispose();base.Dispose();}
}
