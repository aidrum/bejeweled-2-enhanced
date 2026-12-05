namespace Sexy;

// Required native dependencies, supplied by the ported application/widget layer.
// No silent no-op defaults: a session must explicitly bind UI, profile and audio
// services, including the remaining level-completion prefix/save integration.
public sealed class BoardSessionServices
{
    public required BoardUpdateEntryCalls Entry {get;init;}
    public required BoardPreGameplayCalls BeforeGameplay {get;init;}
    public required BoardWhirlpoolCalls Whirlpool {get;init;}
    public required Func<int> SystemRandom {get;init;}
    public required Func<string,NativeTextMetrics> MeasureScoreText {get;init;}
    public required int ScoreFontAscent {get;init;}
    public required Action ShowHint {get;init;}
    public required Func<bool> FirstControlBusy {get;init;}
    public required Func<bool> SecondControlBusy {get;init;}
    public required Action BeginLevelComplete {get;init;}
    public required Action FinalizeProfile {get;init;}
    public required Action UpdateSpecialTutorials {get;init;}
    public required Action CompleteHint {get;init;}
    public required Action ShowUndoDialog {get;init;}
    public required Action EnableControls {get;init;}
    public required Action ShowResults {get;init;}
    public required Action AlternateGameOverDestination {get;init;}
    public required Action<double> SetTransitionImageAlpha {get;init;}
    public required Action DisposeTransitionImage {get;init;}
    public required Action<OriginalDialogRequest> ShowDialog {get;init;}
    public Action? PuzzleSettled {get;init;}
}

// Connects the independently translated native mechanics to DoUpdate's original
// virtual dispatch. Initial board construction/loading remains the app's job.
public sealed class CBoardBej2Session
{
    public CBoardBej2State Board {get;}
    private readonly BoardUpdateCadence cadence;
    private readonly BoardSessionServices services;
    private readonly BoardUpdateCalls updateCalls;
    private int pointerX,pointerY;
    private bool smartSelection=true;

    public CBoardBej2Session(CBoardBej2State board,BoardUpdateCadence cadence,BoardSessionServices services)
    {
        Board=board;this.cadence=cadence;this.services=services;
        board.MeasureScoreText=services.MeasureScoreText;board.ScoreTextAppWidth=board.NativeAppWidth;
        void Detonate(int col,int row)=>board.DetonatePower(col,row,services.SystemRandom);
        bool Resolve()=>board.ResolveMatches(Detonate);
        var fallingCalls=new BoardFallingCalls(Detonate,Resolve,services.UpdateSpecialTutorials,
            services.FinalizeProfile,()=>board.MouseDrag(pointerX,pointerY,smartSelection)){PuzzleSettled=services.PuzzleSettled};
        void Falling()=>board.UpdateFallingPieces(fallingCalls);
        var states=new BoardStateCalls(Falling,()=>board.UpdateSwapAnimation(Resolve,services.ShowDialog),
            ()=>board.UpdateClearingPieces(Falling),
            ()=>board.UpdateGameOver(services.ShowResults,services.AlternateGameOverDestination),
            ()=>board.UpdateWhirlpool(services.Whirlpool),
            ()=>board.UpdateLevelTransition(services.SetTransitionImageAlpha,services.DisposeTransitionImage),
            services.EnableControls);
        updateCalls=new(services.Entry with {UpdateBackground=board.UpdateBackground},services.BeforeGameplay,
            states,services.SystemRandom,services.ScoreFontAscent,services.ShowHint,
            services.FirstControlBusy,services.SecondControlBusy,services.BeginLevelComplete,
            services.FinalizeProfile,services.CompleteHint,services.ShowUndoDialog);
    }

    public void Update()=>Board.Update(cadence,()=>Board.DoUpdate(updateCalls));
    public void MouseDown(int x,int y,int clicks=1,bool smartSelection=true)
    {
        this.smartSelection=smartSelection;
        pointerX=x;pointerY=y;Board.MouseDown(x,y,clicks,services.ShowDialog,smartSelection);
    }
    public void MouseDrag(int x,int y,bool smartSelection=true){this.smartSelection=smartSelection;pointerX=x;pointerY=y;Board.MouseDrag(x,y,smartSelection);}
    public void MouseUp()=>Board.MouseUp();
}
