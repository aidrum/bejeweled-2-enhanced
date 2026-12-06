namespace Sexy;

// Blitz keeps iPhone UI. Only gem sprites opt into the Android artwork set;
// pre-resolved views retain the original logical coordinates/cel layout.
internal static class BlitzGemArtwork
{
    public static Image Image(uint key)
    {
        var image=Res.NativeImages[key];
        if(((Bejeweled2App)GlobalStaticVars.gSexyAppBase).Preferences.IosGraphics)return image;
        bool gem=key is 0x2f6190 or 0x2f6194 or 0x2f61b8 or 0x2f61bc or 0x2f61c0 or 0x2f61c4 or 0x2f61c8 or 0x2f61cc
            or 0x2f61d4 or 0x2f61d8 or 0x2f61dc or 0x2f61e0 or 0x2f61e4 or 0x2f61e8 or 0x2f61ec
            or 0x2f61f0 or 0x2f62bc or 0x2f62c4 or 0x2f62cc or 0x2f62d0 or 0x2f62d4;
        return gem?image.ResolveArtwork(true):image;
    }
}
