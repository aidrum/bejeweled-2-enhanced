namespace Sexy;

public sealed record BoardPreGameplayCalls(Action LoadBackdrop,Action ExchangeBackdropImages,
    Action UpdateBackdrop,Action RemoveDialog,Action<OriginalDialogRequest> ShowDialog,
    Action<string> PlayMusic);

public sealed partial class CBoardBej2State
{
    public bool NeedsInitialBackdrop; // +0x140
    public bool MusicEnabled=true; // +0xce0

    // DoUpdate 0x0007df4c..0x0007e000, including the first Action tutorial and
    // tick-two music branches. Backdrop jobs and dialog lifecycle are synchronous
    // service boundaries here; host integration must retain their native order.
    public void UpdateBeforeGameplay(BoardPreGameplayCalls calls)
    {
        if(NeedsInitialBackdrop)
        {
            if(PuzzleMode&&!CognitoMode)BackdropNumber=1;
            else if(BackdropNumber==-1)BackdropNumber=LevelNumber%BackdropCount;
            calls.LoadBackdrop();calls.ExchangeBackdropImages();
            if(!PuzzleMode||CognitoMode){BackdropNumber=unchecked(BackdropNumber+1)%BackdropCount;calls.LoadBackdrop();}
            NeedsInitialBackdrop=false;
        }
        if(HasBackdrop)calls.UpdateBackdrop();
        if(GameState==7)DirtyRequests=unchecked(DirtyRequests+1);
        if(FieldB8==1 && TimedMode && Tick==430 && TutorialNeeded(5))
        {
            if(ActiveDialogId!=0)calls.RemoveDialog();
            var dialog=new OriginalDialogRequest(16,"Watch out for the timer bar below.  It will go down faster and faster, and you will lose if it completely runs out!",1000,"CONTINUE");
            ActiveDialogId=dialog.Id;DialogRequests.Add(dialog);calls.ShowDialog(dialog);
        }
        if(Tick==2 && MusicEnabled)calls.PlayMusic(TimedMode || PuzzleMode?"MUSICOFFSET_ACTION":"MUSICOFFSET_MAIN");
    }
}
