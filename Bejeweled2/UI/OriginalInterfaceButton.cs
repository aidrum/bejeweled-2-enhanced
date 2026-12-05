namespace Sexy;

// Native InterfaceButton's framework binding. Geometry/input belong to Widget;
// the original interpolation and clock state remain in the translated core.
public class OriginalInterfaceButton(int id,ButtonListener listener) : ButtonWidget(id,listener)
{
    public NativeInterfaceButtonMotion Motion {get;}=new();
    public override void Resize(int x,int y,int width,int height)
    {
        base.Resize(x,y,width,height);
        Motion.X=x;Motion.Y=y;Motion.Width=width;Motion.Height=height;
    }
    public void CenterAt(int x,int y)=>Move(unchecked(x-mWidth/2),unchecked(y-mHeight/2)); // 0x0005b544
    public void ResetTransition()=>Motion.ResetTransition();
    public void SlideIn(int direction,float start,float end)
    {
        Motion.ParentWidth=mParent.mWidth;Motion.ParentHeight=mParent.mHeight;Motion.Visible=mVisible;
        Motion.SlideIn(direction,start,end);
        if(GlobalStaticVars.gSexyAppBase is Bejeweled2App app)app.Viewport.SetSlideStart(this,direction,start,Motion.Position);
        SetVisible(Motion.Visible);
    }
    public void FadeOut(float start,float end)=>Motion.FadeOut(start,end);
    public void FadeIn(float start,float end){Motion.FadeIn(start,end);SetVisible(Motion.Visible);}
    public override void Update()
    {
        Motion.Visible=mVisible;Motion.Update(base.Update,Move);MarkDirty();
    }
}
