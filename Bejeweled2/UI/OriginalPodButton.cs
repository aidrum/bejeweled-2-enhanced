using Microsoft.Xna.Framework;

namespace Sexy;

// Native PodButton, 0x00056698/0x00058514/0x00058338. Live's retained class
// supplies names, while the target geometry and alpha rules live in Core.
public class OriginalPodButton : OriginalInterfaceButton
{
    protected readonly NativePodButton geometry=new();
    protected Image ring;
    public bool HideArtworkForNoFrame;
    public OriginalPodButton(int id,ButtonListener listener,Image image,TRect source,Image ring,string label,Font? font=null)
        :base(id,listener)
    {
        mButtonImage=image;mNormalRect=source;this.ring=ring;mLabel=label;
        if(font is not null)SetFont(font);
        SetColor(0,Color.White); // Native 0x00056698, Color::White global.
        Resize(0,0,Math.Max(source.mWidth,ring.mWidth),Math.Max(source.mHeight,ring.mHeight));
    }
    public override void Resize(int x,int y,int width,int height)
    {
        base.Resize(x,y,width,height);
        if(ring is not null)ComputeFrames();
    }
    protected virtual void ComputeFrames()
    {
        geometry.Width=mWidth;geometry.Height=mHeight;
        geometry.NormalRect=new(mNormalRect.mX,mNormalRect.mY,mNormalRect.mWidth,mNormalRect.mHeight);
        NativeTextMetrics? metrics=string.IsNullOrEmpty(mLabel)||mFont is null?null:new(mFont.StringWidth(mLabel),mFont.GetAscent(),mFont.GetHeight());
        geometry.ComputeFrames(new(0,0,ring.mWidth,ring.mHeight),metrics);
    }
    // PodButton::SetImages0x562e8 retains widget bounds, replaces the normal
    // cel/ring, and recomputes frames through virtual+0x148.
    public void SetImages(Image image,Image border,int cel)
    {mButtonImage=image;mNormalRect=image.GetCelRect(cel);ring=border;ComputeFrames();}
    protected static TRect Rect(NativeSourceRect value)=>new(value.X,value.Y,value.Width,value.Height);
    protected virtual void DrawPill(Graphics g)=>g.DrawImageBox(mNormalRect,Rect(geometry.PillFrame),mButtonImage); // 0x000565c8
    protected virtual void DrawRing(Graphics g)=>g.DrawImageBox(Rect(geometry.RingFrame),ring); // 0x00056344
    protected virtual void DrawLabel(Graphics g){g.SetFont(mFont);g.DrawString(mLabel,geometry.LabelPosition.X,geometry.LabelPosition.Y);}
    public override void Draw(Graphics g)
    {
        g.SetColorizeImages(true);
        foreach(NativePodDraw pass in NativePodButton.BuildDraws(Motion.Opacity,IsButtonDown(),!string.IsNullOrEmpty(mLabel),mFont is not null))
        {
            if(HideArtworkForNoFrame&&!string.IsNullOrEmpty(mLabel)&&pass.Pass!=NativePodPass.Label&&
                GlobalStaticVars.gSexyAppBase is Bejeweled2App app&&app.SecretCodes.State.NoFrame)continue;
            if(pass.Pass==NativePodPass.Label)
            {
                Color label=GetColor(0);g.SetColor(new Color(label.R,label.G,label.B,pass.Alpha));DrawLabel(g);
            }
            else
            {
                g.SetColor(new Color(255,255,255,pass.Alpha));
                if(pass.Pass==NativePodPass.Pill)DrawPill(g);else DrawRing(g);
            }
        }
    }
}

// PodIconButton uses complete, unscaled bitmaps even when a notification badge
// expands the widget/hit bounds. Its vtable overrides the PodButton nine-slice
// passes: 0x00056200 (pill) and 0x000561dc (ring).
public class OriginalPodIconButton(int id,ButtonListener listener,Image image)
    :OriginalPodButton(id,listener,image,new(0,0,image.mWidth,image.mHeight),Res.IMAGE_PAUSE_BUTTON_RING,"")
{
    protected override void DrawPill(Graphics g)=>g.DrawImage(mButtonImage,geometry.PillFrame.X,geometry.PillFrame.Y);
    protected override void DrawRing(Graphics g)=>g.DrawImage(ring,geometry.RingFrame.X,geometry.RingFrame.Y);
}

// Native PodPauseButton 0x000582a8 / 0x000564e8, also retained in Live.
public sealed class OriginalPodPauseButton(int id,ButtonListener listener,Func<bool> paused)
    :OriginalPodIconButton(id,listener,Res.IMAGE_PAUSE_BUTTON_PAUSE)
{
    public override void Draw(Graphics g)
    {
        mButtonImage=paused()?Res.IMAGE_PAUSE_BUTTON_PLAY:Res.IMAGE_PAUSE_BUTTON_PAUSE;
        base.Draw(g);
    }
}

// The original offline/no-avatar PodBlitzButton branches 0x00056bb0 and
// 0x00056ca8 use separate artwork. Online/avatar services are not restored.
public sealed class OriginalOfflineBlitzButton(int id,ButtonListener listener)
    :OriginalPodButton(id,listener,Res.IMAGE_MAINMENU_BUTTONS,new(0,369,265,123),Res.IMAGE_MAINMENU_BUTTON_RING,"BLITZ",Res.FONT_BIG_BUTTON)
{
    protected override void DrawPill(Graphics g)=>g.DrawImage(Res.IMAGE_BLITZ_BUTTON_PILL,geometry.PillFrame.X,unchecked(geometry.PillFrame.Y-1));
    protected override void DrawRing(Graphics g)=>g.DrawImage(Res.IMAGE_BLITZ_BUTTON_RING,geometry.RingFrame.X,geometry.RingFrame.Y);
}
