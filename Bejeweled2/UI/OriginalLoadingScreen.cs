namespace Sexy;

// LoadingScreen ctor0x55710, Draw0x554c8 and cleanup0x55664.
// The four bitmaps are extracted unchanged in size/content from native RGB565
// data by tools/extract-loading-images.mjs, independently of main resources.
public sealed class OriginalLoadingScreen : IDisposable
{
    public NativeLoadingScreen State {get;}=new();
    private readonly Image logo,text,ring,copyright;
    public OriginalLoadingScreen(Bejeweled2App app)
    {
        Image Load(string name)=>app.GetImage("images/loading/"+name,true)??throw new IOException("Missing embedded loading image: "+name);
        logo=Load("logo");text=Load("text");ring=Load("ring");copyright=Load("copyright");
    }
    public void Draw(Graphics g,TRect bounds,TRect safe)
    {
        int centerX=bounds.mX+bounds.mWidth/2;
        int y=bounds.mY+bounds.mHeight/2-logo.mHeight/2-text.mHeight-10;
        g.SetColorizeImages(false);g.SetDrawMode(0);
        g.DrawImage(logo,centerX-logo.mWidth/2,y);
        g.SetDrawMode(1);g.DrawImageRotated(ring,centerX-ring.mWidth/2,y,State.RingAngle);g.SetDrawMode(0);
        g.DrawImage(text,centerX-text.mWidth/2,y+logo.mHeight+10);
        g.DrawImage(copyright,bounds.mX+(bounds.mWidth-copyright.mWidth)/2,safe.mY+safe.mHeight-copyright.mHeight);
    }
    public void Dispose(){logo.Dispose();text.Dispose();ring.Dispose();copyright.Dispose();}
}
