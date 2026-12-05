namespace Sexy;

// Graphics/ownership binding for the original lobby's offline score row.
public sealed class OriginalBlitzOfflineRow : OriginalInterfaceControl
{
    public NativeBlitzOfflineRow Model {get;}=new();
    public void Refresh(NativeBlitzAccount account){Model.Refresh(account);MarkDirty();}
    public override void Draw(Graphics g)=>Model.Draw(mWidth,mHeight,BlitzBoardRenderer.Calls(g,_=>{}),
        ()=>base.Draw(g),(avatar,x,y)=>g.DrawImage((Image)avatar,x,y));
}
