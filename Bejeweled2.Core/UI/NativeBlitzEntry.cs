namespace Sexy;

// Original account virtual slots stay explicit until the offline bridge binds
// their translated getters. These are target slot offsets, not Live APIs.
public sealed record NativeBlitzEntryCalls(Func<int,bool> TutorialNeeded,Func<int,int> AccountQuery,
    Action<int> AccountCommand,Func<int> UiState,Action<int> State,Action<NativeBlitzOfflineDialog> Dialog);
public sealed record NativeBlitzOfflineDialog(int Id,string Message,int PlayId,string PlayLabel,int CancelId,string CancelLabel);

public sealed class NativeBlitzEntry
{
    public bool UpdateNoticeSeen {get;set;} // Process BSS byte0x33b198, notice16.
    public bool OfflineNoticeSeen {get=>UpdateNoticeSeen;set=>UpdateNoticeSeen=value;} // Legacy inferred name.

    // Complete GameApp Blitz entry0x3710c. First-run tutorials and original
    // offline notice/menu routing must precede constructing the mode9 board.
    public void Open(NativeBlitzEntryCalls c)
    {
        if(c.TutorialNeeded(8)){c.State(8);return;}
        if(c.TutorialNeeded(10)){c.State(9);return;}
        if(c.TutorialNeeded(11)){c.State(10);return;}
        if(c.AccountQuery(0x54)==0)
        {
            if(c.AccountQuery(0x50)!=0&&c.UiState()!=15)
            {
                if(c.AccountQuery(0x44)==0)c.Dialog(new(35,
                    "A network connection is not available.  You can still play Blitz offline, but a connection is required to log in to Facebook and share scores with friends on the leaderboard.",
                    1002,"PLAY OFFLINE",1003,"CANCEL")); // UTF32 0x2a7308/0x2a75c4/0x2a75f8.
                else c.State(15);
                return;
            }
            if(c.AccountQuery(0xcc)!=0){c.State(17);return;}
            if(c.AccountQuery(0x4c)!=0&&c.AccountQuery(0x5c)!=1)c.AccountCommand(0x34);
        }
        else if(!UpdateNoticeSeen)
        {UpdateNoticeSeen=true;c.State(16);return;}
        c.State(18);
    }

    // Dialog35 branch of GameApp result0x36afc. Cancel retains its screen.
    public static void OfflineDialogResult(int result,Action<int> state)
    {if(result==1002)state(18);}

    // Complete Blitz result routing0x36690, called from mode9's actual
    // GameOver0x36794. Account acknowledgements retain their original order.
    public static void CompleteRound(NativeBlitzEntryCalls c)
    {
        if(c.AccountQuery(0xb4)!=0){c.State(24);return;}
        if(c.AccountQuery(0x5c)!=0&&c.AccountQuery(0xac)!=0){c.AccountCommand(0xb0);c.State(23);return;}
        if(c.AccountQuery(0xe0)!=0){c.AccountCommand(0xe4);c.State(25);return;}
        if(c.AccountQuery(0xec)!=0){c.AccountCommand(0xf0);c.State(37);return;}
        c.State(19);
    }
}
