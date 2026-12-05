using Microsoft.Xna.Framework;

namespace Sexy;

// Native HighScoreNameDialog 0x000d2b78. EditManager adapts the phone's
// UITextField to Windows keyboard input and an Android native text field.
public sealed class OriginalHighScoreNameWidget : OriginalInterfaceWidget,EditListener
{
    private readonly OriginalPlainTextWidget heading;
    private readonly OriginalImageWidget ring;
    private readonly EditWidget edit;
    private readonly NativeKeyInterpolator<float> fader=NativeKeyInterpolators.Float();
    private readonly NativeHighScoreNameLayoutCalls layout;
    private readonly NativeHighScoreNameTransitionCalls transitions;
    public OriginalHighScoreNameWidget(OriginalInterfaceHost host):base(host)
    {
        heading=new(Res.FONT_TEXT);AddWidget(heading);
        // Target uses SMALL_BUTTON_RING, distinct from Live's PILL_RING.
        ring=new(Res.IMAGE_SMALL_BUTTON_RING,0);AddWidget(ring);
        edit=new(1,this){mMaxChars=8,mKeyboardType=6,mAutoCapitalization=0,mBorderStyle=0};
        edit.SetFont(Res.FONT_TEXT);edit.SetVisible(false);edit.SetColor(0,Color.White);edit.SetColor(2,Color.Black);
        // UIKit supplies black editable text on the phone. The desktop field
        // draws the bitmap instead; override its fixed white layer colors on
        // this owned font copy so the text remains readable on the white field.
        if(edit.mFont is ImageFont font)foreach(var layer in font.mActiveLayerList)layer.mSolidColor=Color.Black;
        edit.SetText(app.Profile.Name);ring.AddWidget(edit);
        NativeUiWidget Geometry(Widget w)=>new(()=>new(w.mX,w.mY,w.mWidth,w.mHeight),r=>w.Resize(r.X,r.Y,r.Width,r.Height),w.Move);
        layout=new(SetVisible,(w,h)=>Resize(0,0,w,h),Geometry(heading),Geometry(ring),Geometry(edit),()=>heading.Compose(NativeHighScoreNameScreen.HeadingLines));
        OriginalInterfaceControl Control(int id)=>id==0?heading:ring;
        transitions=new((id,d,s,e)=>Control(id).SlideIn(d,s,e),(id,s,e)=>Control(id).FadeOut(s,e),edit.SetVisible,
            fader.SetKey,SetTransitionDuration,moving=>edit.mMoving=moving);
    }
    protected override void SetupLayout(int state,uint role,int direction)=>NativeHighScoreNameScreen.Layout(app.mWidth,app.mHeight,layout);
    protected override void BeginEntrance(int state,uint role,int direction)=>NativeHighScoreNameScreen.Enter(transitions);
    protected override void BeginExit(int state,uint role,int direction)=>NativeHighScoreNameScreen.Exit(transitions);
    public override void CompleteUiTransition(int state)
    {base.CompleteUiTransition(state);NativeHighScoreNameScreen.Complete(Screen.Role,()=>app.mWidgetManager.SetFocus(edit));}
    public override void Update()
    {base.Update();NativeHighScoreNameScreen.Update(Screen.Tick,Screen.TransitionEndTick,moving=>edit.mMoving=moving);MarkDirty();}
    public override void Draw(Graphics g)
    {
        int elapsed=unchecked(Screen.Tick-Screen.TransitionStartTick);
        int alpha=NativeHighScoreNameScreen.DimAlpha(fader.Empty,fader.Empty?1:fader.Tick(elapsed));
        g.SetColor(new Color(0,0,0,alpha));g.FillRect(app.DisplayRect);
    }
    public void EditWidgetText(int id,string text)=>NativeHighScoreNameScreen.Submit(text,
        name=>app.Profile.UpdateScoreName((int)app.SelectedMode,app.Statistics.HighScorePosition,name),app.SetUiState);
    public bool AllowChar(int id,char value)=>true; // Native 0x000d1d68.
    public bool AllowText(int id,string text)=>true;
    public bool AllowClear(int id)=>true; // Native 0x000d1d70.
}
