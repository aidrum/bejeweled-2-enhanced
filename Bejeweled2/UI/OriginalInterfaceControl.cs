namespace Sexy;

// Non-button InterfaceControl binding, native 0x0005c510/0x0005c1a0.
public class OriginalInterfaceControl : Widget
{
    public NativeInterfaceControlMotion Motion {get;}=new();
    public override void Resize(int x,int y,int width,int height)
    {base.Resize(x,y,width,height);Motion.X=x;Motion.Y=y;Motion.Width=width;Motion.Height=height;}
    public void SlideIn(int direction,float start,float end)
    {
        Motion.ParentWidth=mParent.mWidth;Motion.ParentHeight=mParent.mHeight;Motion.Visible=mVisible;Motion.SlideIn(direction,start,end);
        if(GlobalStaticVars.gSexyAppBase is Bejeweled2App app)app.Viewport.SetSlideStart(this,direction,start,Motion.Position);
        SetVisible(Motion.Visible);
    }
    public void FadeIn(float start,float end){Motion.FadeIn(start,end);SetVisible(Motion.Visible);}
    public void FadeOut(float start,float end)=>Motion.FadeOut(start,end);
    public override void Update(){Motion.Visible=mVisible;Motion.Update(base.Update,Move);MarkDirty();}
}
