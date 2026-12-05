namespace Sexy;

// Native GameOverDialog constructor 0x0005d108; exact layout/transitions
// are shared Core routines, with original atlas, fonts and widget ownership.
public sealed class OriginalGameOverWidget : OriginalInterfaceWidget,ButtonListener
{
    private readonly OriginalLabelWidget[] labels;
    private readonly Dictionary<NativeGameOverPart,Widget> parts=new();
    private readonly int labelWidth;
    private readonly NativeGameOverLayoutCalls layout;
    private readonly NativeGameOverTransitionCalls transitions;
    public OriginalGameOverWidget(OriginalInterfaceHost host):base(host)
    {
        void Button(NativeGameOverPart part,int id,int cell,string label)
        {var button=new OriginalPodButton(id,this,Res.IMAGE_SMALL_BUTTONS,new(cell%3*105,cell/3*52,105,52),Res.IMAGE_SMALL_BUTTON_RING,label,Res.FONT_BUTTON);parts[part]=button;AddWidget(button);}
        Button(NativeGameOverPart.Play,0,1,"PLAY");Button(NativeGameOverPart.Menu,1,4,"MENU");Button(NativeGameOverPart.Scores,2,3,"SCORES");
        var background=new OriginalImageWidget(Res.IMAGE_ALERT_BG,0);parts[NativeGameOverPart.Background]=background;AddWidget(background);
        labels=new OriginalLabelWidget[10];
        for(int i=0;i<10;i++)
        {
            var label=new OriginalLabelWidget(i<5?NativeGameOverScreen.StatNames[i]:"",Res.FONT_TEXT){Justification=i<5?-1:1};
            label.SetColor(0,Microsoft.Xna.Framework.Color.White);label.SizeToFit();labels[i]=label;AddWidget(label);
            if(i<5)labelWidth=Math.Max(labelWidth,Res.FONT_TEXT.StringWidth(label.Text));
        }
        // Replace the baked mobile orange lettering too, retaining the
        // native272x62 heading box and its original slide/fade/layout.
        var heading=new OriginalLabelWidget("GAME OVER",Res.FONT_HUGE){Justification=0,LineJustification=0};
        heading.Resize(0,0,272,62);heading.SetColor(0,Microsoft.Xna.Framework.Color.White);
        parts[NativeGameOverPart.Heading]=heading;AddWidget(heading);
        NativeUiWidget Geometry(Widget w)=>new(()=>new(w.mX,w.mY,w.mWidth,w.mHeight),r=>w.Resize(r.X,r.Y,r.Width,r.Height),w.Move);
        layout=new(SetVisible,(w,h)=>Resize(0,0,w,h),i=>Geometry(labels[i]),p=>Geometry(parts[p]),(i,s)=>labels[i].Text=s);
        transitions=new((i,d,s,e)=>labels[i].SlideIn(d,s,e),(i,s,e)=>labels[i].FadeOut(s,e),
            (p,d,s,e)=>((OriginalInterfaceControl)parts[p]).SlideIn(d,s,e),
            (p,fadeIn,s,e)=>{if(fadeIn)((OriginalInterfaceControl)parts[p]).FadeIn(s,e);else((OriginalInterfaceControl)parts[p]).FadeOut(s,e);},
            (p,d,s,e)=>((OriginalInterfaceButton)parts[p]).SlideIn(d,s,e),(p,s,e)=>((OriginalInterfaceButton)parts[p]).FadeOut(s,e),SetTransitionDuration);
    }
    protected override void SetupLayout(int state,uint role,int direction)
    {
        var b=app.CurrentBoard??throw new InvalidOperationException("Results require the retained native board.");
        NativeGameOverScreen.Layout(app.mWidth,app.mHeight,labelWidth,b.SessionSeconds,b.ClearedPieceCount,b.BestCascadeLines,b.BestCascadeScore,b.Score,layout);
    }
    protected override void BeginEntrance(int state,uint role,int direction)=>NativeGameOverScreen.Enter(transitions);
    protected override void BeginExit(int state,uint role,int direction)=>NativeGameOverScreen.Exit(transitions);
    public void ButtonDepress(int id)
    {if(id==0)app.StartFreshBoard();else if(id==1)app.ReturnToMainMenu();else if(id==2)app.SetUiState(14);}
    public void ButtonPress(int id)=>app.PlaySample(Res.SOUND_CLICK);
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}
    public void ButtonMouseEnter(int id){}
    public void ButtonMouseLeave(int id){}
    public void ButtonMouseMove(int id,int x,int y){}
}
