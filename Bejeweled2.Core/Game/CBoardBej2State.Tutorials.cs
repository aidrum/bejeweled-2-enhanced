namespace Sexy;

public sealed partial class CBoardBej2State
{
    // Board +0xb4 is a piece pointer, not a boolean. Keep the existing entry
    // gate alongside the managed identity used by original tutorial drawing.
    public CPieceBej2? TutorialPiece;

    // ARMv7 0x00078f18. The ordinary board's tips are separate from the
    // excluded Puzzle scripts. The last power/hypercube in row-major order
    // wins; the power branch has priority even when its profile tip is disabled.
    public void UpdateSpecialTutorials(Action<OriginalDialogRequest> present)
    {
        if(PuzzleMode)return;
        CPieceBej2? power=null,hyper=null;
        foreach(var piece in Grid)
        {
            if(piece is null)continue;
            if(piece.Color==10)hyper=piece;
            else if(piece.Byte(0x70)!=0)power=piece;
        }
        if(power is not null && FieldE68==0)
        {
            if(TutorialNeeded(1))
                Show(power,new(28,FieldE69
                    ?"Create POWER GEMS by merging 4 gems of the same color.  These new gems will explode when matched, scoring extra points!"
                    :"You created a POWER GEM by merging 4 gems of the same color.  This new gem will explode when matched, scoring extra points!",
                    1000,"CONTINUE","POWER GEM",1));
            FieldE68=1;
        }
        else if(hyper is not null && FieldE6A==0)
        {
            if(TutorialNeeded(2))
                Show(hyper,new(29,"You created a HYPER CUBE by merging 5 gems of the same color.  Swap it with a gem to clear all gems of that color onscreen!",1000,"CONTINUE","HYPER CUBE",1));
            FieldE6A=1;
        }
        void Show(CPieceBej2 piece,OriginalDialogRequest request)
        {
            ScoreTexts.Clear();FieldC8=0f;TutorialPiece=piece;FieldB4=true;
            ActiveDialogId=request.Id;DialogRequests.Add(request);present(request);
        }
    }

    // ARMv7 0x00078094 thunk -> 0x0007809c. Ordinary alert-result cases only;
    // Puzzle undo/hint/redo and the separate Blitz callbacks are not exposed.
    public void OrdinaryDialogResult(int dialog,int result)
    {
        ActiveDialogId=0;
        if(dialog is not (16 or 28 or 29))return;
        TutorialPiece=null;FieldB4=false;
        if(result==1000)MarkTutorialSeen(dialog==16?5:dialog==28?1:2);
    }
}
