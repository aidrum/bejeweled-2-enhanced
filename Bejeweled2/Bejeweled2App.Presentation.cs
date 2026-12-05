namespace Sexy;

// User-selected rendering policy, independent of native board/save state.
public sealed partial class Bejeweled2App
{
    internal OriginalBoardBackdrops? ActiveBackdrops {get;set;}
    private Image? androidMenuLandscape,androidMenuPortrait;
    private void LoadMobileMenuBackdrops()
    {
        androidMenuLandscape=GetImage("images/android/backdrops/bkg",true)??throw new IOException("Missing Android menu backdrop.");
        androidMenuPortrait=GetImage("images/android/backdrops/vbkg",true)??throw new IOException("Missing Android menu backdrop.");
    }
    public void DrawDefaultMenuBackdrop(Graphics g)
    {
        using var background=SecretCodes.BackgroundScope();
        if(SecretCodes.DrawBackdrop(g,BackdropImages.Current(IsLandscape()),DisplayRect))return;
        if(Preferences.PcBackgrounds){MenuBackdrop!.Draw(g);return;}
        bool landscape=IsLandscape();
        Image image=Preferences.IosGraphics?Res.Image(landscape?"IMAGE_MAINMENU_BKG_LANDSCAPE":"IMAGE_MAINMENU_BKG_PORTRAIT"):
            (landscape?androidMenuLandscape:androidMenuPortrait)!;
        g.SetDrawMode(0);g.SetColorizeImages(false);Viewport.DrawBackground(g,image);
    }
    public void SetPcBackgrounds(bool enabled)
    {if(Preferences.PcBackgrounds==enabled)return;Preferences.SetPcBackgrounds(enabled);RefreshPresentationBackdrops();}
    public void SetIosGraphics(bool enabled)
    {
        if(Preferences.IosGraphics==enabled)return;
        Preferences.SetIosGraphics(enabled);
        if(!Preferences.PcBackgrounds)RefreshPresentationBackdrops();
        else foreach(var screen in screens)screen?.MarkDirty();
    }
    private void RefreshPresentationBackdrops()
    {
        if(boardScreen?.View.Board is {} board)
            board.BackdropCount=board.CognitoMode?5:Preferences.PcBackgrounds?OriginalBoardBackdrops.Count:OriginalBoardBackdrops.MobileCount;
        if(CurrentBlitzBoard is {} blitz)
            blitz.BackdropCount=Preferences.PcBackgrounds?OriginalBoardBackdrops.BlitzCount:OriginalBoardBackdrops.MobileBlitzCount;
        ActiveBackdrops?.RefreshCurrent();
        // The retained menu leases the refreshed board image; continuity
        // remains session-only, outside all preference/native save payloads.
        foreach(var screen in screens)screen?.RefreshViewportLayout();
        XnaGame.ResetElapsedTime();
    }
    private void DisposeMobileMenuBackdrops()
    {androidMenuLandscape?.Dispose();androidMenuPortrait?.Dispose();androidMenuLandscape=androidMenuPortrait=null;}
}
