namespace Sexy;

// Native calls whose complete routines live outside the falling update. The
// runtime must bind translated methods; fixtures may isolate individual calls.
public sealed record BoardFallingCalls(Action<int,int> Detonate,Func<bool> ResolveMatches,
    Action UpdateSpecialTutorials,Action FinalizeProfile,Action MouseDrag)
{public Action? PuzzleSettled {get;init;}}

public readonly record struct BoardTextRequest(string Text,int Duration);

public sealed partial class CBoardBej2State
{
    public int FieldB8;                  // +0xb8, board presentation state.
    public int FallingPauseTicks;        // +0xe4
    public bool AlternatingGravity;      // +0xcc1, legacy flag, not exposed as a mode.
    public int LastLandingSoundTick;     // +0x337c
    public int BestCascadeLines;         // +0xd4
    public int BestCascadeScore;         // +0xd8
    public bool Field33F8;
    public bool PointerHeld;             // +0x3440
    public bool GameOver;                // +0xc4
    public int SessionStartTick;         // +0x3350
    public int SessionBaselineSeconds;   // +0x3354
    public int SessionSeconds;           // +0xcc
    public int GameOverWait;             // +0x3380
    public int Field3474;
    public double TimedAwardBase,TimedAwardScale,TimedAwardCap; // Native app +0x308,+0x310,+0x318.
    public List<BoardTextRequest> BoardTextRequests {get;}=[];

    // ARMv7 0x00079bf4, in-scope mobile-mode paths. Its legacy Puzzle branch
    // is deliberately unreachable: Puzzle is absent from this mobile port.
    public void UpdateFallingPieces(BoardFallingCalls calls)
    {
        if(FallingPauseTicks>=1){FallingPauseTicks--;return;}
        if(FieldB8!=1)return;
        bool settled=true;
        for(int row=0;row<8;row++)
        {
            for(int col=0;col<8;col++)
            {
                CPieceBej2? piece=Grid[row*8+col];
                if(piece is null || piece.Int(0x78)<=0)continue;
                int delay=unchecked(piece.Int(0x78)-1);piece.Int(0x78,delay);
                if(delay==0)
                {
                    calls.Detonate(piece.Col,piece.Row);
                    if(GameState==0)ApplyGravityAndRefill();
                }
                else settled=false;
            }
        }
        int landings=0,landingX=0;
        for(int row=0;row<8;row++)
        {
            float target=PieceTargetY(row);
            for(int col=0;col<8;col++)
            {
                CPieceBej2? piece=Grid[row*8+col];if(piece is null)continue;
                if(piece.Y==target){piece.Float(0x1c,0f);continue;}
                piece.Y+=piece.Float(0x1c);
                if(GravityInverted?piece.Y<=target:piece.Y>=target)
                {
                    landings++;piece.Y=target;landingX=unchecked(landingX+(int)piece.X+20);
                }
                if(GravityInverted)piece.Float(0x1c,piece.Float(0x1c)-.046875f);
                else piece.Float(0x1c,piece.Float(0x1c)+(AlternatingGravity?.046875f:.1125f));
                settled=false;
            }
        }
        if(landings>0 && Math.Abs(unchecked(LastLandingSoundTick-Tick))>9)
        {
            LastLandingSoundTick=Tick;
            SoundEvents.Add(new("SOUND_GEM_HIT",SoundPan(landingX/landings)));
        }
        if(settled && GameState==0)
        {
            if(calls.ResolveMatches())GameState=5;
            else
            {
                if(!Field33F8)
                {
                    BestCascadeLines=Math.Max(BestCascadeLines,ComboSoundIndex);
                    BestCascadeScore=Math.Max(BestCascadeScore,CascadeScore);
                }
                bool legalMove=HasLegalMove();
                GameState=1;
                if(AlternatingGravity)
                {
                    GravityInverted=!GravityInverted;
                    for(int row=0;row<4;row++)
                    {
                        for(int col=0;col<8;col++)
                        {
                            int opposite=7-row;
                            CPieceBej2 top=Grid[row*8+col]!,bottom=Grid[opposite*8+col]!;
                            bottom.Row=row;Grid[row*8+col]=bottom;
                            top.Row=opposite;Grid[opposite*8+col]=top;
                        }
                    }
                }
                if(TimedMode)
                {
                    double award=TimedAwardBase+(CascadeScore/ScoreMultiplier)*TimedAwardScale;
                    Field3474=unchecked(Field3474+(int)(Math.Min(award,TimedAwardCap)*100.0));
                }
                bool bombDetonated=false;
                if(Field3459)
                {
                    for(int row=0;row<8;row++)
                    {
                        for(int col=0;col<8;col++)
                        {
                            CPieceBej2? piece=Grid[row*8+col];
                            if(piece is null || piece.Color!=9)continue;
                            if(piece.Int(0x58)==0){calls.Detonate(col,row);bombDetonated=true;}
                            else piece.Int(0x58,unchecked(piece.Int(0x58)-1));
                        }
                    }
                    Field3459=false;
                    if(bombDetonated){GameState=5;SoundEvents.Add(new("SOUND_BOMB_EXPLODE",0));}
                }
                if(!legalMove && !bombDetonated)
                {
                    GameOver=true;
                    // PC Puzzle falling0x5a9ced: only a completely empty
                    // grid is solved; rocks/bombs left behind still block it.
                    if(PuzzleMode)
                    {
                        SelectedPiece=null;FieldE70=false;
                        GameState=Grid.Any(p=>p is not null)?17:16;
                        (calls.PuzzleSettled??throw new InvalidOperationException("Puzzle completion service is required."))();
                    }
                    else if(TimedMode)GameState=11;
                    else
                    {
                        BoardTextRequests.Add(new("NO MOVES!",80));
                        SoundEvents.Add(new("SOUND_NO_MORE_MOVES",0));
                        SelectedPiece=null;FieldE70=false;StoppedSounds.Add(0x1b);
                        SessionSeconds=unchecked(SessionBaselineSeconds+(int)(((ulong)unchecked((uint)(Tick-SessionStartTick))*0x51eb851fUL)>>37));
                        GameState=6;GameOverWait=200;
                        calls.FinalizeProfile();
                    }
                }
            }
            calls.UpdateSpecialTutorials();
        }
        if(GameState==1 && PointerHeld)calls.MouseDrag();
        DirtyRequests=unchecked(DirtyRequests+1);
    }
}
