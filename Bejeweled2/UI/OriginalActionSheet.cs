using Microsoft.Xna.Framework;

namespace Sexy;

// Native SimpleDialog 0x00059ce0. This binds its button-only sheet branch;
// rich text and image bodies will use their separately translated layout.
public sealed class OriginalActionSheet : Widget,ButtonListener
{
    private readonly Bejeweled2App app;
    public override bool? UseArtworkOverrides=>!app.IsBlitzArtwork&&!app.Preferences.IosGraphics;
    private readonly NativeActionSheet state=new();
    private readonly OriginalPodButton[] buttons;
    private readonly OriginalPodButton? cancel;
    private readonly OriginalPodButton? destructive;
    private readonly Action<int> completed;
    private readonly string? message;
    private IReadOnlyList<NativeTextLine> lines=Array.Empty<NativeTextLine>();
    private TRect layoutWindow,layoutSafe;
    private int layoutHeight,textLeft;
    public OriginalActionSheet(Bejeweled2App app,IReadOnlyList<(int Id,string Label)> choices,
        (int Id,string Label)? cancel,Action<int> completed,string? message=null,(int Id,string Label)? destructive=null,bool blitzStyle=false)
    {
        this.app=app;this.completed=completed;this.message=message;mZOrder=100;mClip=false;
        buttons=choices.Select(c=>Button(c.Id,c.Label,0)).ToArray();
        if(cancel is {} c)this.cancel=Button(c.Id,c.Label,1);
        if(destructive is {} d)this.destructive=Button(d.Id,d.Label,4);
        OriginalPodButton Button(int id,string label,int cell)
        {
            // Dialogoid button factory0x54884: style byte selects the Blitz
            // option pill/border and cel0 for every choice, including Cancel.
            Image image=blitzStyle?Res.IMAGE_BLITZ_OPTION_BUTTON:Res.IMAGE_SMALL_BUTTONS;
            var button=new OriginalPodButton(id,this,image,blitzStyle?image.GetCelRect(0):new(cell%3*105,cell/3*52,105,52),
                blitzStyle?Res.IMAGE_BLITZ_OPTION_BORDER:Res.IMAGE_SMALL_BUTTON_RING,label,Res.FONT_BUTTON);
            AddWidget(button);return button;
        }
    }
    private static NativeUiWidget Geometry(Widget w)=>new(()=>new(w.mX,w.mY,w.mWidth,w.mHeight),r=>w.Resize(r.X,r.Y,r.Width,r.Height),w.Move);
    public void Present()
    {
        LayoutSheet();
        if(!state.Present())return;
        MoveSheet(0,0);SetDisabled(true);app.mWidgetManager.AddWidget(this);app.mWidgetManager.AddBaseModal(this);app.ModalOpen();
    }
    private void LayoutSheet()
    {
        layoutWindow=app.DisplayRect;layoutSafe=app.Viewport.WindowSafeBounds;layoutHeight=app.mHeight;
        textLeft=layoutSafe.mX-layoutWindow.mX;
        int? titleHeight=null;
        if(message is not null)
        {
            var text=NativePlainText.Compose(message,Math.Max(1,layoutSafe.mWidth-40),Res.FONT_TEXT.StringWidth,Res.FONT_TEXT.CharWidthKern,Res.FONT_TEXT.GetAscent(),Res.FONT_TEXT.GetLineSpacing());
            lines=text.Lines;titleHeight=text.Height;
        }
        state.Layout(layoutSafe.mWidth,app.mHeight,buttons.Select(Geometry).ToArray(),cancel is null?null:Geometry(cancel),titleHeight,destructive is null?null:Geometry(destructive));
        foreach(var child in mWidgets)child.Move(child.mX+textLeft,child.mY);
        Resize(state.Frame.X,state.Frame.Y,layoutWindow.mWidth,state.Frame.Height);
        if(state.Duration>0)
        {
            state.Position.Clear();state.Position.SetKey(0,new(0,0),false,true);
            state.Position.SetKey(state.Duration,new(state.Frame.X,state.Frame.Y),true,true);
        }
    }
    public bool Cancel()
    {
        if(cancel is null)return false;
        ButtonDepress(cancel.mId);return true;
    }
    public override void SetDisabled(bool disabled){base.SetDisabled(disabled);foreach(var child in mWidgets)child.SetDisabled(disabled);}
    public override void Update()
    {
        if(layoutWindow!=app.DisplayRect||layoutSafe!=app.Viewport.WindowSafeBounds||layoutHeight!=app.mHeight)LayoutSheet();
        // Native SimpleDialog::Update does not call Widget::Update.
        state.Update(mParent is not null,MoveSheet,SetDisabled,()=>
        {
            app.mWidgetManager.RemoveBaseModal(this);app.mWidgetManager.RemoveWidget(this);app.ModalClose();
            completed(state.Result);Dispose();
        });
        if(mParent is not null){var p=state.Position.Tick(state.Tick);MoveSheet(p.X,p.Y);}
        MarkDirty();
    }
    private void MoveSheet(int x,int y)=>Move(x+app.DisplayRect.mX,y+app.Viewport.WindowSafeBounds.mY+app.Viewport.WindowSafeBounds.mHeight-app.mHeight);
    public override void Draw(Graphics g)
    {
        var v=state.Viewport;g.SetColor(new Color(0,0,0,state.Alpha));
        var display=app.DisplayRect;g.FillRect(display.mX-mX,display.mY-mY,display.mWidth,display.mHeight);
        int bottomPadding=app.DisplayRect.mY+app.DisplayRect.mHeight-app.Viewport.WindowSafeBounds.mY-app.Viewport.WindowSafeBounds.mHeight;
        g.SetColorizeImages(false);g.DrawImageBox(new TRect(0,v.Height,mWidth,unchecked(mHeight-v.Height+bottomPadding)),Res.IMAGE_ACTION_SHEET_BG);
        g.SetColor(Color.White);g.SetFont(Res.FONT_TEXT);
        foreach(var line in lines)g.DrawString(line.Text,unchecked(textLeft+20+line.X),unchecked(v.Height+20+line.Baseline));
    }
    public void ButtonDepress(int id){state.Result=id;state.Dismiss();}
    public void ButtonPress(int id)=>app.PlaySample(Res.SOUND_CLICK);
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}
    public void ButtonMouseEnter(int id){}
    public void ButtonMouseLeave(int id){}
    public void ButtonMouseMove(int id,int x,int y){}
}
