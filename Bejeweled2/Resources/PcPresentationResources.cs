namespace Sexy;

internal static class PcPresentationResources
{
    public static Font Huge {get;private set;}=null!;
    public static int Whirlpool {get;private set;}=-1;
    public static IEnumerable<float> LoadSteps()
    {
        Huge=new PcLargeTextFont(GlobalStaticVars.gSexyAppBase);yield return 0;
        Whirlpool=GlobalStaticVars.gSexyAppBase.mSoundManager.LoadSound("sounds/pc/whirlpool1.wav");
        if(Whirlpool<0)throw new IOException("Missing PC whirlpool sound.");yield return 0;
    }
    public static void Dispose()
    {
        if(Huge is PcLargeTextFont font){font.Dispose();font.DisposeImage();Huge=null!;}
        if(Whirlpool>=0)GlobalStaticVars.gSexyAppBase.mSoundManager.ReleaseSound((uint)Whirlpool);
        Whirlpool=-1;
    }
}
