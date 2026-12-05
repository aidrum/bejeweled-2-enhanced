using Microsoft.Xna.Framework;

namespace Sexy;

// Original HelpScreen0x26680. Native screen/animation/Draw logic is
// translated in Core; this class binds existing widgets/fonts/images/graphics.
public sealed class OriginalHelpWidget : OriginalInterfaceWidget,ButtonListener
{
    private readonly NativeHelpScreen model=new();
    private readonly NativeHelpAnimation animation=new();
    private readonly NativeHelpGrid grid=new();
    private readonly OriginalFancyTextWidget title;
    private NativeFancyText titleText=new();
    private readonly OriginalPodButton back;
    private readonly NativeHelpLayoutCalls layout;
    private readonly NativeHelpTransitionCalls transitions;
    private readonly NativeHelpUpdateCalls update;
    private readonly List<NativeGemDraw> images=new(20);
    public OriginalHelpWidget(OriginalInterfaceHost host):base(host)
    {
        title=new(Res.FONT_BUTTON){mMouseVisible=false};AddWidget(title);
        // Native Help owns/updates/draws this title explicitly. Keep framework
        // ownership for shared motion bounds, suppress its automatic passes.
        title.mWidgetFlagsMod.mRemoveFlags|=5;
        back=new(0,this,Res.IMAGE_SMALL_BUTTONS,new(105,0,105,52),Res.IMAGE_SMALL_BUTTON_RING,"BACK",Res.FONT_BUTTON);AddWidget(back);
        NativeUiWidget Geometry(Widget w)=>new(()=>new(w.mX,w.mY,w.mWidth,w.mHeight),r=>w.Resize(r.X,r.Y,r.Width,r.Height),w.Move);
        layout=new(SetVisible,(w,h)=>Resize(0,0,w,h),Geometry(title),Geometry(back),Res.FONT_BUTTON.GetHeight,
            ()=>{titleText=new(){Width=title.mWidth,Height=title.mHeight};titleText.Clear();title.Composition=titleText;},
            ()=>titleText.Font=OriginalFancyTextWidget.Metrics(0,Res.FONT_BUTTON),v=>titleText.Alignment=v,
            ()=>titleText.Color=new(255,255,255,255),(text,spacing)=>titleText.AddWrappedText(text,spacing),extra=>titleText.NewLine(extra),
            option=>titleText.ComposeFinish(option),
            small=>back.SetImages(small?Res.IMAGE_SMALL_BUTTONS:Res.IMAGE_BLITZ_OPTION_BUTTON,
                small?Res.IMAGE_SMALL_BUTTON_RING:Res.IMAGE_BLITZ_OPTION_BORDER,small?1:0),label=>back.mLabel=label,SetupGrid);
        transitions=new((id,d,s,e)=>{if(id==0)title.SlideIn(d,s,e);else back.SlideIn(d,s,e);},
            (id,s,e)=>{if(id==0)title.FadeOut(s,e);else back.FadeOut(s,e);},model.Fader.Clear,model.Fader.SetKey,SetTransitionDuration,
            AnimatePanel,animation.Apply,animation.Clear);
        update=new(title.Update,model.Fader.Tick,animation.UpdateInt,animation.UpdateFloat,()=>animation.AtEnd,AnimatePanel,MarkDirty);
    }
    private void SetupGrid()=>grid.Setup(model.Rotation[model.PanelIndex],mWidth,mHeight,app.mWidth,Res.FONT_TEXT.GetHeight);
    private void AnimatePanel(int index){model.PanelIndex=index;animation.Configure(model.Rotation[index],SetupGrid);}
    protected override void SetupLayout(int state,uint role,int direction)
    {model.Layout(state,app.mWidth,app.mHeight,layout);back.Move(back.mX,back.mY+app.Viewport.BottomOffset(app.mHeight));}
    protected override void BeginEntrance(int state,uint role,int direction)=>model.Enter(state,transitions);
    protected override void BeginExit(int state,uint role,int direction)=>model.Exit(transitions);
    public override void Update(){base.Update();model.Update(Screen.Tick,Screen.TransitionStartTick,Screen.TransitionEndTick,true,update);}
    public override void Draw(Graphics g)
    {
        // Help Draw0x2719c initially selects FONT_TEXT, then calls the title
        // directly. FancyText Draw0x437fc replaces Graphics+0x3c with its last
        // chunk's font and does not restore it. Caption wrapping0x169c64 uses
        // that active font. Preserve it across our position-only title scope.
        g.SetFont(Res.FONT_TEXT);
        images.Clear();var calls=new NativeHelpDrawCalls(images.Add,
            (r,color)=>{g.SetDrawMode(0);g.SetColor(new Color(color.R,color.G,color.B,color.A));g.FillRect(app.Viewport.CanvasRect(r));},
            ()=>{g.PushState();g.Translate(title.mX,title.mY);title.Draw(g);var font=g.GetFont();g.PopState();g.SetFont(font);},
            (r,text,spacing,align,color)=>
            {
                app.GemRenderer.DrawRequests(g,images);images.Clear();g.SetDrawMode(0);g.SetColor(new Color(color.R,color.G,color.B,color.A));
                g.WriteWordWrapped(new TRect(r.X,r.Y,r.Width,r.Height),text,spacing,align);
            },(key,frame)=>{var r=Res.NativeImages[key].GetCelRect(frame);return new(r.mX,r.mY,r.mWidth,r.mHeight);},
            key=>Res.NativeImages[key].mNumRows*Res.NativeImages[key].mNumCols);
        if(model.Rotation.Count==0)return;
        NativeHelpDrawing.Draw(model.Rotation[model.PanelIndex],mWidth,mHeight,Screen.Tick,model.Alpha,grid,animation,
            model.StarFade,model.StarRotation,model.StarRotation2,app.mHeight<app.mWidth,calls);
    }
    public void ButtonDepress(int id)=>NativeHelpScreen.Button(id,Screen.UiState,v=>app.SetTutorialNeeded(v,false),
        app.OpenBlitz,app.SetUiState);
    public void ButtonPress(int id)=>app.PlaySample(Res.SOUND_CLICK);
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}
    public void ButtonMouseEnter(int id){}
    public void ButtonMouseLeave(int id){}
    public void ButtonMouseMove(int id,int x,int y){}
}
