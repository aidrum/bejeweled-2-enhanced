using Microsoft.Xna.Framework;

namespace Sexy;

// Original Sexy::Alert0x52b08 and Dialogoid ownership. This binds the original
// centered widget; SimpleDialog/action sheets remain a separate class.
public sealed class OriginalAlertWidget : Widget,ButtonListener
{
    private readonly Bejeweled2App app;
    public override bool? UseArtworkOverrides=>!app.IsBlitzArtwork&&!app.Preferences.IosGraphics;
    private readonly OriginalDialogRequest request;
    private readonly NativeAlert state=new(){ButtonCount=1};
    private readonly OriginalPodButton button;
    private readonly OriginalFancyTextWidget text;
    private readonly NativeAlertCalls calls;
    private NativeAlertLayoutResult? layout;
    private bool removed,disposed;
    public OriginalAlertWidget(Bejeweled2App app,OriginalDialogRequest request,Action<int> completed)
    {
        this.app=app;this.request=request;
        mZOrder=100;mPriority=1;mHasAlpha=true;mHasTransparencies=true;mClip=false;
        text=new(Res.FONT_TEXT,Res.FONT_TINY_TEXT){mMouseVisible=false};AddWidget(text);
        int cell=request.ButtonColor;
        button=new(request.ButtonId,this,Res.IMAGE_SMALL_BUTTONS,new(cell%3*105,cell/3*52,105,52),Res.IMAGE_SMALL_BUTTON_RING,request.ButtonText,Res.FONT_BUTTON);
        AddWidget(button);
        calls=new(Layout,SetDisabled,()=>
        {removed=false;app.mWidgetManager.AddWidget(this);app.mWidgetManager.AddBaseModal(this);app.ModalOpen();},SetVisible,Remove,
            result=>{Console.WriteLine($"[alert] completed id={request.Id} result={result}");completed(result);},
            (_,fadeIn,start,end)=>{if(fadeIn)button.FadeIn(start,end);else button.FadeOut(start,end);},
            (fadeIn,start,end)=>{if(fadeIn)text.FadeIn(start,end);else text.FadeOut(start,end);});
    }
    private void Layout()
    {
        Resize(0,0,app.mWidth,app.mHeight);
        layout=NativeAlertLayout.Layout(app.mWidth,app.mHeight,request.Heading,request.Body,
            OriginalFancyTextWidget.Metrics(0,Res.FONT_TEXT),OriginalFancyTextWidget.Metrics(1,Res.FONT_TINY_TEXT),[new(1f,button.mHeight)]);
        text.Composition=layout.Text;var r=layout.TextFrame;text.Resize(r.X,r.Y,r.Width,r.Height);
        r=layout.Buttons[0];button.Resize(r.X,r.Y,r.Width,r.Height);
    }
    public void Present()
    {
        state.Present(calls);Console.WriteLine($"[alert] present id={request.Id} heading={request.Heading} body={request.Body}");
        if(DebugScript.Active)Console.WriteLine($"[alert] button center={button.mX+button.mWidth/2},{button.mY+button.mHeight/2} label={button.mLabel} labelWidth={Res.FONT_BUTTON.StringWidth(button.mLabel)} box={layout?.Box}");
    }
    public override void SetDisabled(bool disabled){base.SetDisabled(disabled);button.SetDisabled(disabled);}
    public override void Update(){state.Visible=mVisible;state.Update(calls);MarkDirty();}
    public override void Draw(Graphics g)
    {
        if(layout is null)return;var draw=state.Draw(layout.Box);
        g.SetColor(new Color(0,0,0,draw.Dimmer));g.FillRect(app.DisplayRect);
        g.SetColor(new Color(255,255,255,draw.Opacity));g.SetColorizeImages(true);
        var r=draw.Box;g.DrawImageBox(new TRect(r.X,r.Y,r.Width,r.Height),Res.IMAGE_ALERT_BG);
    }
    private void Remove()
    {
        if(removed)return;removed=true;
        app.mWidgetManager.RemoveBaseModal(this);app.mWidgetManager.RemoveWidget(this);app.ModalClose();app.SafeDeleteWidget(this);
    }
    // Host lifecycle cleanup without acknowledging the native tutorial.
    public void RemoveImmediately()=>Remove();
    // Native pre-gameplay replacement removes the widget and requests safe
    // deletion directly; it does not call Dialogoid::Dismiss or its listener.
    public void RemoveWithoutDismiss()
    {if(removed)return;removed=true;app.mWidgetManager.RemoveWidget(this);app.SafeDeleteWidget(this);}
    // Android/desktop Back adapts to the only original button on these alerts.
    public void Back()=>ButtonDepress(request.ButtonId);
    public void ButtonDepress(int id)=>state.Button(id,calls);
    public void ButtonPress(int id){} // Board DialogListener::DialogButtonPress0x12e14 is bx lr.
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}
    public void ButtonMouseEnter(int id){}
    public void ButtonMouseLeave(int id){}
    public void ButtonMouseMove(int id,int x,int y){}
    public override void Dispose()
    {
        if(disposed)return;disposed=true;
        RemoveWidget(button);button.Dispose();RemoveWidget(text);text.Dispose();base.Dispose();
    }
}
