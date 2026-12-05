using Microsoft.Xna.Framework;

namespace Sexy;

// Original background screen: constructor 0x00055164, layout 0x00054f90,
// entrance/exit 0x00054f60/0x00054f38, Draw 0x00054df0.
public sealed class OriginalMenuBackgroundWidget(OriginalInterfaceHost host,
    Func<bool> retainAppBackdrop) : OriginalInterfaceWidget(host)
{
    private Image? image;
    private OriginalBackdropLease? current;
    private OriginalBackdropLease? previous;
    public OriginalBackdropLease? RetainDisplayedBackdrop()=>current?.Retain();
    protected override void SetupLayout(int state,uint role,int direction)
    {
        SetVisible(true);Resize(0,0,app.mWidth,app.mHeight);
        var target=app.RetainMenuBackdrop(direction==1);
        var targetImage=target?.Image;
        bool wasAbsent=Screen.Role==0;
        var next=wasAbsent&&role!=0&&retainAppBackdrop()&&!ReferenceEquals(targetImage,app.BackdropImages.Current(direction==1))
            ?app.BackdropImages.Retain(direction==1):null;
        ReleasePrevious();previous=next;
        current?.Dispose();current=target;image=targetImage;
    }
    protected override void BeginEntrance(int state,uint role,int direction){if(previous is not null)SetTransitionDuration(.8f);}
    protected override void BeginExit(int state,uint role,int direction)=>SetVisible(false);
    private void ReleasePrevious(){previous?.Dispose();previous=null;}
    public override void CompleteUiTransition(int state){base.CompleteUiTransition(state);ReleasePrevious();}
    public override void Draw(Graphics g)
    {
        g.PushState();
        try
        {
            if(previous is null){DrawTarget();return;}
            // Retain native0x46534 transition time, but composite the entire
            // scene before fading. Per-layer alpha makes additive stars/fog
            // and overlapping planet art show seams during the Blitz return.
            int duration=unchecked(Screen.TransitionEndTick-Screen.TransitionStartTick);
            float fraction=duration==0?1f:(float)Math.Max(unchecked(Math.Min(Screen.TransitionEndTick,Screen.Tick)-Screen.TransitionStartTick),0)/(float)duration;
            g.SetDrawMode(0);g.SetColorizeImages(false);
            if(fraction>=.5f)DrawTarget();else app.Viewport.DrawBackground(g,previous.Image);
            int alpha=(int)((fraction<.5f?fraction*2f:(1f-fraction)*2f)*255f);
            g.SetDrawMode(0);g.SetColor(new Color(0,0,0,Math.Clamp(alpha,0,255)));g.FillRect(app.DisplayRect);
        }
        finally{g.PopState();app.SecretCodes.DrawMenuSnow(g);}
        void DrawTarget(){if(image is null)app.DrawDefaultMenuBackdrop(g);else{g.SetColorizeImages(false);app.Viewport.DrawBackground(g,image);}}
    }
    public override void Dispose(){ReleasePrevious();current?.Dispose();current=null;base.Dispose();}
}
