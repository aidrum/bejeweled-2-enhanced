namespace Sexy;

// Board-overlay entrance region: Start0x1d630, Update0x1d758's+d0 branch,
// and Draw0x1e3f0's+d0 branch. Other overlay regions stay with their owners.
public sealed class NativeBoardIntro
{
    // Board::Enter0xf788 queries slots4(board),8(lobby),20(boost selector)
    // in the preceding state. It does not compare that state to4/8/20.
    public static bool RetainsBackground(int previousState)=>NativeInterfaceApp.HasScreenRole(previousState,4)||
        NativeInterfaceApp.HasScreenRole(previousState,8)||NativeInterfaceApp.HasScreenRole(previousState,20);
    public bool Active;
    public int Delay;
    public float Progress;
    public void Start(Action beginTransition)
    {beginTransition();Active=true;Delay=1;Progress=0;}
    public void Update(Func<int> boardTick,Action boardUpdate,Action<uint> sound,Action releasePrevious,
        Action finishTransition,Action beginBoard,Action dirty)
    {
        if(!Active)return;
        if(Delay>0){Delay=unchecked(Delay-1);if(Delay==0)sound(0x2f63c8);}
        else
        {
            if(boardTick()==0)boardUpdate();Progress+=.02f;
            // ARM BLE retains Progress==1.0; finish only after it exceeds1.
            if(Progress>1f){Active=false;releasePrevious();finishTransition();beginBoard();}
        }
        dirty();
    }
    public void Draw(int tick,int width,int height,Action previous,Func<NativePoint> currentSize,
        Action<NativeSourceRect,NativeSourceRect> currentRegion,Action<NativeSourceRect,NativeSourceRect> ring,
        Action<int> drawMode,Action<bool> fastStretch)
    {
        if(!Active)return;previous();
        float diameter=(width<=height?320f:480f)*((Progress*Progress)*4f+.01f);int size=unchecked((int)diameter);
        int cx=width/2,cy=height/2,reveal=unchecked((int)((float)size/2.72f));
        var destination=Intersect(new(cx-reveal/2,cy-reveal/2,reveal,reveal),new(0,0,width,height));
        float inverse=1f/Math.Min(Progress+.25f,1f);
        var source=new NativeSourceRect(unchecked((int)((float)cx-(float)(cx-destination.X)*inverse)),
            unchecked((int)((float)cy-(float)(cy-destination.Y)*inverse)),unchecked((int)((float)destination.Width*inverse)),unchecked((int)((float)destination.Height*inverse)));
        var dimensions=currentSize();source=Intersect(source,new(0,0,dimensions.X,dimensions.Y));
        currentRegion(destination,source);drawMode(1);fastStretch(false);
        if(Progress<1f)
        {
            int halfTick=tick/2,frame=halfTick%10;
            ring(new(cx-size/2,cy-size/2,size,size),new(frame*100,0,100,100));
        }
        fastStretch(true);drawMode(0);
    }
    private static NativeSourceRect Intersect(NativeSourceRect a,NativeSourceRect b)
    {
        int x=Math.Max(a.X,b.X),right=Math.Min(unchecked(a.X+a.Width),unchecked(b.X+b.Width));
        int y=Math.Max(a.Y,b.Y),bottom=Math.Min(unchecked(a.Y+a.Height),unchecked(b.Y+b.Height));
        return right-x<0||bottom-y<0?new(0,0,0,0):new(x,y,unchecked(right-x),unchecked(bottom-y));
    }
}
