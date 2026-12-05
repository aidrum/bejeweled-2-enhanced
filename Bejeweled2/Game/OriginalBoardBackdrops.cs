namespace Sexy;

// Native Board loader 0x0001190c (thread thunk 0x00012080), queue wrapper
// 0x0000f904, image exchange 0x00010a8c and GameApp getter 0x00036c58.
// File decoding is synchronous on this host. The original pending/current pair
// and exchange order remain separate; gameplay callbacks retain that order.
public sealed class OriginalBoardBackdrops(Bejeweled2App app,bool blitz=false) : IDisposable
{
    public const int Count=29;
    public const int BlitzCount=8;
    public const int MobileCount=12,MobileBlitzCount=6;
    // Fixed planet/background correspondence supplied by the user. Later
    // Puzzle/Cognito scenery has no mobile counterpart and stays PC artwork.
    private static ReadOnlySpan<int> PuzzleMobileOrder=>[4,12,11,9,8,7,6,5,3,2,1];
    public int SelectedCount=>app.Preferences.PcBackgrounds?(blitz?BlitzCount:Count):(blitz?MobileBlitzCount:MobileCount);
    public MobileGameMode Mode {get;set;}
    private OriginalBackdropLease? pendingPortrait,pendingLandscape;
    private readonly Dictionary<string,OriginalBackdropLease> prepared=[];
    private int? pendingIndex,currentIndex;
    private string? pendingFile,currentFile;
    public Image Current(bool landscape)=>app.BackdropImages.Current(landscape);
    public void Load(int index)
    {
        var files=Paths(index);LoadPair(files.Landscape,files.Portrait);
        pendingIndex=index;pendingFile=null;
    }
    private (string Landscape,string Portrait) Paths(int index)
    {
        int entry=blitz?index-12:index;
        if(entry<0||entry>=(blitz?BlitzCount:Count))throw new ArgumentOutOfRangeException(nameof(index));
        if(app.Preferences.PcBackgrounds)
        {string file=blitz?"images/pc-backdrops/blitz/blitz_"+(entry+1):PcPath(index);return(file,file);}
        // Native app0x382e0 names landscape1..18. Blitz uses entries13..18;
        // only the first12 have Android replacements, in authored h/v crops.
        int number;
        if(!blitz&&Mode is MobileGameMode.Puzzle or MobileGameMode.Cognito)
        {
            if(entry>=PuzzleMobileOrder.Length){string file=PcPath(index);return(file,file);}
            number=PuzzleMobileOrder[entry];
        }
        else number=blitz?13+entry%MobileBlitzCount:1+entry%MobileCount;
        string root=blitz||app.Preferences.IosGraphics?"images/backdrops/":"images/android/backdrops/";
        return(root+"landscape"+number+"h",root+"landscape"+number+"v");
    }
    private static string PcPath(int index)=>"images/pc-backdrops/"+
        (index<17?"backdrop"+index.ToString("D2"):"planetpack1_"+(index-17).ToString("D2"));
    // Decode/upload before starting the visible entrance. The native first
    // Update still performs its original Load/Exchange/Load-next sequence;
    // those calls consume prepared leases without advancing the board early.
    public void PrepareInitial(int index)
    {
        if(blitz||index<0||index>=Count)throw new ArgumentOutOfRangeException(nameof(index));
        foreach(int item in new[]{index,(index+1)%SelectedCount})
        {
            var files=Paths(item);
            foreach(string file in new[]{files.Landscape,files.Portrait})
                if(!prepared.ContainsKey(file))prepared.Add(file,LoadImage(file));
        }
    }
    public void LoadFile(string file)
    {LoadPair(file,file);pendingIndex=null;pendingFile=file;}
    private void LoadPair(string landscape,string portrait)
    {
        pendingPortrait?.Dispose();pendingLandscape?.Dispose();pendingPortrait=pendingLandscape=null;
        pendingLandscape=Take(landscape);
        pendingPortrait=landscape==portrait?pendingLandscape.Retain():Take(portrait);
        OriginalBackdropLease Take(string file)=>prepared.Remove(file,out var ready)?ready:LoadImage(file);
    }
    private OriginalBackdropLease LoadImage(string file)
    {
        Image image=app.GetImage(file,true)??throw new IOException("Missing PC backdrop: "+file);
        // PC0x59becc: Twilight mirrors and halves RGB; Finity swaps R/B.
        // Apply once to the owned full-resolution texture, before entry begins.
        if(Mode is MobileGameMode.Twilight or MobileGameMode.Finity)
        {
            var pixels=new Microsoft.Xna.Framework.Color[image.mWidth*image.mHeight];image.Texture.GetData(pixels);
            if(Mode==MobileGameMode.Twilight)
                for(int y=0;y<image.mHeight;y++)for(int x=0;x<image.mWidth/2;x++)
                {
                    int a=y*image.mWidth+x,b=y*image.mWidth+image.mWidth-1-x;var first=pixels[a];var last=pixels[b];
                    pixels[a]=new(last.R>>1,last.G>>1,last.B>>1,255);pixels[b]=new(first.R>>1,first.G>>1,first.B>>1,255);
                }
            else for(int i=0;i<pixels.Length;i++){var c=pixels[i];pixels[i]=new(c.B,c.G,c.R,c.A);}
            image.Texture.SetData(pixels);
        }
        return OriginalBackdropLease.Own(image);
    }
    public void Exchange()
    {
        if(pendingPortrait is null || pendingLandscape is null)return;
        app.BackdropImages.Assign(pendingLandscape,pendingPortrait);
        currentIndex=pendingIndex;currentFile=pendingFile;app.ActiveBackdrops=this;
        pendingLandscape.Dispose();pendingPortrait.Dispose();pendingPortrait=pendingLandscape=null;
    }
    public void RefreshCurrent()
    {
        // Settings may change while a next-level image is already queued.
        // Replace pixels without losing that pending/current handoff.
        bool queued=pendingLandscape is not null;int? next=pendingIndex;string? nextFile=pendingFile;
        foreach(var image in prepared.Values)image.Dispose();prepared.Clear();
        if(currentIndex is {} index){Load(index);Exchange();}
        else if(currentFile is {} file){LoadFile(file);Exchange();}
        if(queued){if(next is {} item)Load(item);else if(nextFile is {} path)LoadFile(path);}
    }
    public void UseChristmasBackdrop()
    {
        using var image=LoadImage("images/pc-backdrops/backdrop02");
        app.BackdropImages.Assign(image,image);
    }
    public void RestoreSecretBackdrop()
    {RefreshCurrent();}
    public void Dispose()
    {
        pendingPortrait?.Dispose();pendingLandscape?.Dispose();pendingPortrait=pendingLandscape=null;
        foreach(var image in prepared.Values)image.Dispose();prepared.Clear();
        if(ReferenceEquals(app.ActiveBackdrops,this))app.ActiveBackdrops=null;
    }
}
