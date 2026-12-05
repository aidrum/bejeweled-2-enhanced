namespace Sexy;

public sealed partial class Bejeweled2App
{
    private readonly GithubUpdateChecker updateChecker=new();
    private int updateMenuTicks;
    public void SetCheckForUpdates(bool enabled)
    {
        Preferences.SetCheckForUpdates(enabled);
        if(enabled)_=updateChecker.StartAsync();
        else{updateChecker.TakeUpdate();updateMenuTicks=0;}
    }
    private void CheckUpdatePrompt()
    {
        if(!Preferences.CheckForUpdates){updateChecker.TakeUpdate();updateMenuTicks=0;return;}
        // Match the other ports: never interrupt loading, gameplay, a menu
        // transition or another dialog. Wait one settled second (100 updates).
        if(interfaceState.State!=2||interfaceState.OutstandingTransitions!=0||interfaceInputLocked||
            mWidgetManager.mBaseModalWidget is not null||actionSheet is not null||!XnaGame.IsActive)
        {updateMenuTicks=0;return;}
        if(updateMenuTicks<100)updateMenuTicks++;
        if(updateMenuTicks<100||updateChecker.TakeUpdate() is not {} release)return;
        string message="Update Available\n\nA new version of Bejeweled 2 is available!\n\n"+
            "Current version: "+GithubUpdateChecker.VersionText+"\nNew version: "+release.Version;
        actionSheet=new(this,new[]{(1000,"DOWNLOAD")},(1003,"CANCEL"),result=>
        {actionSheet=null;if(result==1000)OpenURL(release.Url);},message);
        actionSheet.Present();
    }
}
