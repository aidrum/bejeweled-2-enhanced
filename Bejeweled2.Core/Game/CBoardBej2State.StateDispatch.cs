namespace Sexy;

// Dependencies called by the native state switch. The complete runtime binds
// translated routines; the native dispatch fixtures isolate these same calls.
public sealed record BoardStateCalls(Action Falling,Action Swap,Action Clear,
    Action GameOver,Action Whirlpool,Action LevelTransition,Action EnableControls);

public sealed partial class CBoardBej2State
{
    public int FieldE30; // +0xe30
    public float BoardFade; // +0x3344
    public float BoardTextAlpha; // Native app's board-text widget +0x180.

    // DoUpdate 0x0007db78, state dispatch region 0x0007ed70–0x0007ef48,
    // including out-of-line switch cases. Lightning/effect updates follow this
    // region in the complete native method and are not dispatched here.
    public void UpdateState(BoardStateCalls calls)
    {
        if(unchecked((uint)GameState)<2)Field3494=Math.Min(Field3494+.025f,1f);
        switch(GameState)
        {
            case 0:calls.Falling();break;
            case 2:case 3:case 4:calls.Swap();break;
            case 5:calls.Clear();break;
            case 6:calls.GameOver();break;
            case 9:calls.Whirlpool();break;
            case 10:calls.LevelTransition();break;
            case 11:UpdateDroppingBoard();break;
            case 12:
                FieldE30=0;BoardFade+=.01f;
                if(BoardFade>1f)
                {
                    BoardTextRequests.Add(new($"LEVEL {LevelDisplayNumber}",80));
                    if(!PuzzleMode){FallingPauseTicks=25;GameState=0;}
                    else GameState=1;
                    calls.EnableControls();
                }
                DirtyRequests=unchecked(DirtyRequests+1);break;
            case 17:BoardTextAlpha=Math.Max(BoardTextAlpha-.025f,0f);break;
        }
    }

    // Native state 11: one random trigger per column, consumed from bottom to
    // top, with the original delay between starting and moving each gem.
    private void UpdateDroppingBoard()
    {
        DirtyRequests=unchecked(DirtyRequests+1);
        bool complete=true;
        for(int col=0;col<8;col++)
        {
            bool start=GlobalRandom.Next()%15==0;
            for(int row=7;row>=0;row--)
            {
                CPieceBej2? piece=Grid[row*8+col];if(piece is null)continue;
                if(piece.FallVelocity==0f)
                {
                    if(start){piece.FallVelocity=1f;start=false;}
                }
                else
                {
                    piece.Y+=piece.FallVelocity;piece.FallVelocity+=.18f;
                }
                if(piece.Y<unchecked(BoardHeight+32))complete=false;
            }
        }
        if(complete){Field3474=200;InitializePieces();}
    }
}
