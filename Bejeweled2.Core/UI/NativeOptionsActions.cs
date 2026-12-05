namespace Sexy;

public sealed record NativeOptionsActionCalls(Action<int> State,Action<int> Dialog,Action<string> Message,
    Action<int,string> Choice,Action<int,string> Cancel,Action Present,Action Restart,
    Func<bool> RestartGate,Func<string> RestartMessage);
public sealed record NativeOptionsResultCalls(Action<int> State,Action<string> OpenUrl,Action Restart,Func<bool> RestartGate);

public static class NativeOptionsActions
{
    public const string LegalUrl="http://labs.popcap.com/facebook/iphone-bj2/terms.php"; // 0x002b5b08
    // Complete OptionsDialog::ButtonDepress 0x0001673c. Keep target's surprising
    // Legal caption/message: 0x256eec "Exit the game?", 0x256f28 "EXIT".
    // Dialog result 45 opens terms; it does not exit the application.
    public static void Button(int id,int state,int mode,NativeOptionsActionCalls c)
    {
        bool inGame=unchecked((uint)(state-4))<2;
        switch(id)
        {
            case 0:c.State(inGame?20:state==29?18:state==33?32:2);break;
            case 1:c.Dialog(0);c.Choice(1002,mode==9?"QUIT":"SAVE AND QUIT");c.Cancel(1003,"CANCEL");c.Present();break;
            case 2:c.State(inGame?(mode==9?11:7):state==29?30:state==33?34:6);break;
            case 3:c.Dialog(45);c.Message("Exit the game?");c.Choice(1000,"EXIT");c.Cancel(1003,"CANCEL");c.Present();break;
            case 4:c.State(inGame?13:state==29?31:state==33?35:12);break;
            case 5:
                c.Restart();
                if(!c.RestartGate()){c.State(32);break;}
                c.Dialog(39);c.Message(c.RestartMessage());c.Choice(1002,"CONTINUE");c.Present();break;
        }
    }
    // Original DialogResult thunk 0x15cbc -> 0x15cc4, dialogs 0 and 45.
    // The remaining online/service dialogs are separate, untranslated branches.
    public static void Result(int dialog,int result,int mode,NativeOptionsResultCalls c)
    {
        if(dialog==45){if(result==1000)c.OpenUrl(LegalUrl);return;}
        if(dialog!=0 || result!=1002)return;
        if(mode!=9){c.State(2);return;}
        c.Restart();c.State(c.RestartGate()?24:19);
    }
}
