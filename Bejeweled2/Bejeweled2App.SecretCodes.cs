namespace Sexy;

public sealed partial class Bejeweled2App
{
    public bool ApplySecretCode(string code)
    {
        if(!SecretCodes.ActiveInScene)return false;
        bool snow=SecretCodes.State.Xmas,colors=SecretCodes.State.ImageCodes.Count!=0;
        if(!SecretCodes.State.Apply(code))return false;
        if(CurrentBoard is {} board)board.PcSecretSlomo=SecretCodes.State.Slomo;
        // PC0x59d5df changes the current backdrop only on XMAS activation.
        // Toggling it off leaves the ice planet until the next normal exchange.
        if(!snow&&SecretCodes.State.Xmas)
        {
            if(ActiveBackdrops is {} backdrops)backdrops.UseChristmasBackdrop();
            else
            {
                using var ice=OriginalBackdropLease.Own(GetImage("images/pc-backdrops/backdrop02",true)??throw new IOException("Missing XMAS backdrop."));
                BackdropImages.Assign(ice,ice);
            }
            if(SecretCodes.MenuVisible){keepGameMenuBackdrop=true;screens[2]?.RefreshViewportLayout();}
        }
        else if(code.Trim().Equals("NORMAL",StringComparison.OrdinalIgnoreCase)&&colors)
        {
            if(ActiveBackdrops is {} backdrops)backdrops.RestoreSecretBackdrop();
            else keepGameMenuBackdrop=false;
            if(SecretCodes.MenuVisible)screens[2]?.RefreshViewportLayout();
        }
        return true;
    }
}
