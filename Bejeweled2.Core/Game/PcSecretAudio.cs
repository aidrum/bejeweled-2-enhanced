namespace Sexy;

// PC GameApp::PlaySample0x5dbe9a; doubles0x62f8c0=-2 and0x62a810=12.
// Hyper's non-whirlpool branch explicitly loads1, not0. Values are semitones.
public static class PcSecretAudio
{
    public static double Pitch(MobileGameMode mode,bool whirlpool)=>mode switch
    {MobileGameMode.Twilight=>-2,MobileGameMode.Hyper=>whirlpool?12:1,_=>0};
}
