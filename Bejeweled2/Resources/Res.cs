namespace Sexy;

public sealed record AtlasEntry(string Name, string Atlas, uint Global, int X, int Y,
    int Width, int Height, int Rows, int Cols, int AnimType, int FrameDelay, int BeginDelay, int EndDelay);

public static partial class Res
{
    internal static readonly Image[] AtlasImages;
    private static ResourceManager manager = null!;
    public static readonly Dictionary<uint, Image> NativeImages = new();
    public static int LoadingTaskCount {get;private set;}
    static Res() => AtlasImages = new Image[AtlasEntries.Length];

    // ARMv7 app loading 0x0003c23c, atlas extraction 0x000dfa38, unpacker 0x000df5d4.
    // This combines native resource globals into managed lookup tables; every
    // rectangle/animation value in AtlasEntries is recovered from the original.
    public static void Load(ResourceManager resources)
    { foreach(float progress in LoadSteps(resources)){} }

    // Host schedules these GPU/audio operations between rendered loading
    // frames. Original resource groups and atlas-before-font ordering remain.
    public static IEnumerable<float> LoadSteps(ResourceManager resources)
    {
        manager = resources;
        if (!manager.ParseResourcesFile("resources.xml"))
            throw new IOException(manager.GetErrorText());
        int completed=0,total=manager.GetNumResources("Atlases")+manager.GetNumResources("Main")+AndroidArtwork.LoadingTaskCount+BlitzRareResources.LoadingTaskCount+2;
        LoadingTaskCount=total;
        manager.StartLoadResources("Atlases");
        while(manager.LoadNextResource())yield return (float)++completed/total;
        if(manager.HadError())throw new IOException(manager.GetErrorText());
        manager.SetGroupAsLoaded("Atlases");
        for (int i = 0; i < AtlasEntries.Length; i++)
        {
            AtlasEntry entry = AtlasEntries[i];
            Image parent = manager.GetImageThrow(entry.Atlas);
            var image = new Image(parent, entry.X, entry.Y, entry.Width, entry.Height)
            {
                mNumRows = entry.Rows,
                mNumCols = entry.Cols,
            };
            if (entry.AnimType != 0)
            {
                image.mAnimInfo = new AnimInfo
                {
                    mAnimType = (AnimType)entry.AnimType,
                    mFrameDelay = entry.FrameDelay,
                };
                image.mAnimInfo.Compute(Math.Max(entry.Rows, entry.Cols), entry.BeginDelay, entry.EndDelay);
            }
            AtlasImages[i] = image;
            NativeImages.Add(entry.Global, image);
        }
        manager.StartLoadResources("Main");
        while(manager.LoadNextResource())yield return (float)++completed/total;
        if(manager.HadError())throw new IOException(manager.GetErrorText());
        manager.SetGroupAsLoaded("Main");
        foreach(float ignored in PcPresentationResources.LoadSteps())yield return (float)++completed/total;
        foreach(float ignored in AndroidArtwork.LoadSteps())yield return (float)++completed/total;
        foreach(float ignored in BlitzRareResources.LoadSteps())yield return (float)++completed/total;
        Console.WriteLine($"Loaded {AtlasImages.Length} original atlas sprites, main images, fonts and sounds.");
    }

    public static Image Image(string name) => manager.GetImageThrow(name);
    public static Font Font(string name) => name=="FONT_HUGE"?PcPresentationResources.Huge:manager.GetFontThrow(name);
    public static Font MobileFont(string name) => manager.GetFontThrow(name);
    public static int Sound(string name) => manager.GetSoundThrow(name);
}
