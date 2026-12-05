using System.Text.Json;

namespace Sexy;

// Presentation adaptation, requested 2026-12-04. Native iOS Image objects,
// globals, dimensions/cels and all gameplay requests remain authoritative.
// Android cels are repacked into that logical layout by prepare-android-art.py.
internal static class AndroidArtwork
{
    private static readonly List<Image> owned=[];
    public static Image PuzzleButton {get;private set;}=null!;
    public static int LoadingTaskCount
    {get{using var json=JsonDocument.Parse(ContentFS.ReadAllBytes("images/android/AndroidArt.json"));return json.RootElement.GetProperty("pages").GetArrayLength();}}
    public static IEnumerable<float> LoadSteps()
    {
        using var json=JsonDocument.Parse(ContentFS.ReadAllBytes("images/android/AndroidArt.json"));
        var pages=new List<Image>();
        foreach(var page in json.RootElement.GetProperty("pages").EnumerateArray())
        {
            var image=GlobalStaticVars.gSexyAppBase.GetImage("images/android/"+page.GetProperty("file").GetString(),true)
                ??throw new IOException("Missing Android artwork page.");
            owned.Add(image);pages.Add(image);yield return 0;
        }
        foreach(var sprite in json.RootElement.GetProperty("sprites").EnumerateArray())
        {
            string name=sprite.GetProperty("name").GetString()!;
            var r=sprite.GetProperty("rect");var scale=sprite.GetProperty("scale");
            if(name=="IMAGE_PUZZLE_BUTTON")
            {
                var classic=Res.IMAGE_MAINMENU_BUTTONS;
                PuzzleButton=new Image(classic,classic.mS,classic.mT,265,123)
                {ArtworkOverride=new Image(pages[sprite.GetProperty("page").GetInt32()],r[0].GetInt32(),r[1].GetInt32(),265,123)
                    {TexelScaleX=scale[0].GetSingle(),TexelScaleY=scale[1].GetSingle()}};
                continue;
            }
            int index=Array.FindIndex(Res.AtlasEntries,e=>e.Name==name);
            if(index<0||name.Contains("FONT",StringComparison.Ordinal))throw new IOException("Invalid Android artwork binding: "+name);
            var original=Res.AtlasImages[index];
            original.ArtworkOverride=new Image(pages[sprite.GetProperty("page").GetInt32()],r[0].GetInt32(),r[1].GetInt32(),original.mWidth,original.mHeight)
            {TexelScaleX=scale[0].GetSingle(),TexelScaleY=scale[1].GetSingle(),mNumRows=original.mNumRows,mNumCols=original.mNumCols};
        }
    }
    public static void Dispose()
    {
        foreach(var image in Res.AtlasImages)if(image is not null)image.ArtworkOverride=null!;
        foreach(var image in owned)image.Dispose();owned.Clear();
    }
}
