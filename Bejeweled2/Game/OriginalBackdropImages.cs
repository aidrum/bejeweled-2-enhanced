namespace Sexy;

// Host ownership for the app's shared backgrounds+264/+270. Native
// SharedImageRef copy/assignment/release0x168f58/0x1691a4/0x168fc0 retain
// the image until all users have released it; GPU deletion is host-owned.
public sealed class OriginalBackdropLease : IDisposable
{
    private sealed class Storage(Image image){public readonly Image Image=image;public int References=1;}
    private Storage? storage;
    public Image Image=>(storage??throw new ObjectDisposedException(nameof(OriginalBackdropLease))).Image;
    private OriginalBackdropLease(Storage storage)=>this.storage=storage;
    public static OriginalBackdropLease Own(Image image)=>new(new Storage(image));
    public OriginalBackdropLease Retain()
    {
        var value=storage??throw new ObjectDisposedException(nameof(OriginalBackdropLease));value.References++;return new(value);
    }
    public void Dispose()
    {if(storage is not {} value)return;storage=null;if(--value.References==0)value.Image.Dispose();}
}

public sealed class OriginalBackdropImages : IDisposable
{
    private OriginalBackdropLease? landscape,portrait;
    public Image Current(bool isLandscape)=>(isLandscape?landscape:portrait)?.Image??
        Res.Image(isLandscape?"IMAGE_MAINMENU_BKG_LANDSCAPE":"IMAGE_MAINMENU_BKG_PORTRAIT");
    public OriginalBackdropLease? Retain(bool isLandscape)=>(isLandscape?landscape:portrait)?.Retain();
    // Native Board::ProcessImages0x10a8c clears the app pair, copies both
    // pending references into the app, then the caller clears its pending pair.
    public void Assign(OriginalBackdropLease nextLandscape,OriginalBackdropLease nextPortrait)
    {
        landscape?.Dispose();portrait?.Dispose();
        landscape=nextLandscape.Retain();portrait=nextPortrait.Retain();
    }
    public void Dispose(){landscape?.Dispose();portrait?.Dispose();landscape=portrait=null;}
}
