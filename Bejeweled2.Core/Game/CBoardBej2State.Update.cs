namespace Sexy;

public sealed record BoardUpdateCalls(BoardUpdateEntryCalls Entry,BoardPreGameplayCalls BeforeGameplay,
    BoardStateCalls State,Func<int> SystemRandom,int ScoreFontAscent,Action ShowHint,
    Func<bool> FirstControlBusy,Func<bool> SecondControlBusy,Action BeginLevelComplete,
    Action FinalizeProfile,Action CompleteHint,Action ShowUndoDialog);

public sealed partial class CBoardBej2State
{
    // Original CBoardBej2::DoUpdate 0x0007db78. Every translated region is
    // sequenced here in instruction order; UI/virtual services stay explicit.
    public void DoUpdate(BoardUpdateCalls calls)
    {
        if(!BeginDoUpdate(calls.Entry))return;
        UpdateBeforeGameplay(calls.BeforeGameplay);
        UpdateActionClockAndPresentation();
        UpdateProgressAndScore(calls.ShowHint);
        UpdatePieceEffects(calls.SystemRandom);
        UpdateScoreTexts(calls.ScoreFontAscent);
        CheckLevelEnd(calls.FirstControlBusy,calls.SecondControlBusy,calls.BeginLevelComplete,calls.FinalizeProfile);
        UpdateState(calls.State);
        if(GameState==13 || LightningBolts.Count!=0)UpdateLightning(calls.SystemRandom);
        UpdateEffects();
        UpdateBackground();
        DirtyRequests=unchecked(DirtyRequests+1);
        UpdateAmbientEffects(calls.SystemRandom);
        UpdateChainVoice();
        UpdateTail(calls.CompleteHint,calls.ShowUndoDialog);
    }
}
