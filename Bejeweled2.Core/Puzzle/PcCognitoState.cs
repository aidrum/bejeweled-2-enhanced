using System.Text.Json;

namespace Sexy;

// PC0x5a9729 shuffled puzzle pool,0x594fd2 mirror/color permutation,
//0x5a9979 completion,0x5aac20 four-success level advance and0x5ab385 hint.
// Content acquisition and mobile presentation remain host services.
public sealed class PcCognitoState
{
    public CBoardBej2State Board {get;}
    public PcPuzzleSession Puzzle {get;private set;}=null!;
    public List<int> Remaining {get;}=[];
    public int Current {get;private set;}
    public int Total {get;private set;}
    public int Solved {get;private set;}
    public int ScoreAtStart {get;private set;}
    public bool Complete {get;private set;}
    private byte[] initial=[];
    private readonly Func<int,PcPuzzleDefinition> definition;
    private readonly Func<int,PcPuzzleSolution?> solution;
    private readonly Action<string> music;
    public Action? BeginWarp;

    public PcCognitoState(CBoardBej2State board,int count,Func<int,PcPuzzleDefinition> definition,
        Func<int,PcPuzzleSolution?> solution,Action<string> music,byte[]? saved=null)
    {
        Board=board;this.definition=definition;this.solution=solution;this.music=music;
        if(saved is not null){Restore(saved,count);return;}
        Total=count;Remaining.AddRange(Enumerable.Range(0,count));
        // Two original global31-bit MT draws on every one of count*5 passes,
        // including rejected near-neighbor indices. This is not Fisher-Yates.
        for(int i=0;i<count*5;i++)
        {
            int a=unchecked((int)board.GlobalRandom.Next())%count;
            int b=a+unchecked((int)board.GlobalRandom.Next())%5-2;
            if(b>=0&&b<count)(Remaining[a],Remaining[b])=(Remaining[b],Remaining[a]);
        }
        NextPuzzle();
    }
    private void BindPuzzle()
    {
        foreach(var history in Board.BoardHistory)history.Clear();Array.Fill(Board.BoardHistoryPosition,-1);
        Board.MoveTreeNodes.Clear();Board.MoveTreeEdges.Clear();Board.MoveTreeNode=-1;Board.MoveTreeHints=false;
        Board.HintUseCount=0;Board.MirroredInput=false;Board.GameState=1;Board.GameOver=false;Board.FallingPauseTicks=0;
        Board.CognitoSolvedThisLevel=Math.Min(Board.CognitoSolvedThisLevel,4);
        Puzzle=new(definition(Current),solution(Current),1,Board.GlobalRandom,()=>0,music,Board);
        Puzzle.Restore(Board.SerializeBoardSnapshot());
    }
    private void NextPuzzle()
    {
        Current=Remaining[0];Remaining.RemoveAt(0);ScoreAtStart=Board.Score;BindPuzzle();
        // PC0x594fd2: random horizontal mirror, then seven random swaps of
        // the seven normal colors. Solution moves mirror at the input boundary.
        if((unchecked((int)Board.GlobalRandom.Next())&1)==0)
        {
            for(int y=0;y<8;y++)for(int x=0;x<4;x++)
                (Board.Grid[y*8+x],Board.Grid[y*8+7-x])=(Board.Grid[y*8+7-x],Board.Grid[y*8+x]);
            foreach(var p in Board.Grid)if(p is not null){p.Col=7-p.Col;p.X=p.Col*40;}
            Board.MirroredInput=true;
        }
        int[] colors=[0,1,2,3,4,5,6];
        for(int i=0;i<7;i++)
        {
            int a=unchecked((int)Board.GlobalRandom.Next())%7,b=unchecked((int)Board.GlobalRandom.Next())%7;
            (colors[a],colors[b])=(colors[b],colors[a]);
        }
        foreach(var p in Board.Grid)if(p is not null&&p.Color<7)p.Color=colors[p.Color];
        initial=Board.SerializeBoardSnapshot();Board.LevelAnnounceDelay=-1;
        // PC0x5a9729 begins by zeroing+0x15fac. The previous puzzle's
        // final match clears its gems; the new board uses the shared fade-in.
        Board.GemShowPercent=0;
    }
    public void Settled()
    {
        if(Board.GameState!=16)return;
        if(Board.HintUseCount==0){Solved++;Board.CognitoSolvedThisLevel++;}
        if(Remaining.Count==0){Complete=true;Board.GameState=20;return;}
        if(Board.CognitoSolvedThisLevel==4){BeginWarp?.Invoke();return;}
        NextPuzzle();
    }
    public void AdvanceLevel()
    {
        Board.LevelNumber++;Board.LevelDisplayNumber++;Board.ScoreMultiplier+=.5;
        Board.CognitoSolvedThisLevel=0;NextPuzzle();
        Board.GameState=12;Board.BoardFade=0;Board.FallingPauseTicks=0;
    }
    public bool Hint()
    {
        if(Complete)return false;
        if(Board.GameState==17&&Puzzle.HasSolution)Puzzle.UndoToSolvable();
        if(Board.HintUseCount==0)Board.Score=ScoreAtStart;
        return Puzzle.ShowHint();
    }
    public bool Undo(){bool result=!Complete&&Puzzle.Undo();if(Board.HintUseCount>0)Board.Score=ScoreAtStart;return result;}
    // PC0x59bb11 restores the oldest board, then records it at the head.
    public void ResetPuzzle(){Puzzle.Restore(initial);Board.Score=ScoreAtStart;Board.RecordBoardSnapshot();}

    // Host envelope around translated PC snapshot/history/pool data. It is
    // separate from ordinary native v4 payloads; no PC/iOS cross-load claim.
    private sealed record SaveData(int Version,int Current,int[] Remaining,int Total,int Solved,int Level,
        int LevelSolved,double Multiplier,int ScoreAtStart,int Hints,bool Mirrored,bool Complete,
        int State,byte[] Snapshot,byte[] Initial,byte[][] History,int HistoryPosition,byte[] Random,int Seconds);
    public byte[] Save()
    {
        bool rollback=Board.GameState is 0 or 2 or 3 or 4 or 5&&Board.BoardHistory[1].Count>0;
        byte[] snapshot=rollback?Board.BoardHistory[1][0]:Board.SerializeBoardSnapshot();
        return JsonSerializer.SerializeToUtf8Bytes(new SaveData(1,Current,Remaining.ToArray(),Total,Solved,Board.LevelNumber,
            Board.CognitoSolvedThisLevel,Board.ScoreMultiplier,ScoreAtStart,Board.HintUseCount,Board.MirroredInput,Complete,
            rollback?1:Board.GameState,snapshot,initial,Board.BoardHistory[1].ToArray(),Board.BoardHistoryPosition[1],
            Board.Random.Serialize(),Board.SessionBaselineSeconds+Math.Max(0,Board.Tick-Board.SessionStartTick)/100));
    }
    private void Restore(byte[] bytes,int count)
    {
        var data=JsonSerializer.Deserialize<SaveData>(bytes)??throw new InvalidDataException("Empty Cognito save.");
        if(data.Version!=1||data.Total!=count||data.Current<0||data.Current>=count||data.Remaining.Any(i=>i<0||i>=count)||
            data.Remaining.Distinct().Count()!=data.Remaining.Length||data.Remaining.Contains(data.Current))throw new InvalidDataException("Invalid Cognito puzzle pool.");
        Current=data.Current;Total=data.Total;Solved=data.Solved;ScoreAtStart=data.ScoreAtStart;Complete=data.Complete;
        Remaining.AddRange(data.Remaining);Board.LevelNumber=data.Level;Board.LevelDisplayNumber=data.Level+1;
        Board.CognitoSolvedThisLevel=data.LevelSolved;Board.ScoreMultiplier=data.Multiplier;BindPuzzle();
        Puzzle.Restore(data.Snapshot);initial=data.Initial;Board.HintUseCount=data.Hints;Board.MirroredInput=data.Mirrored;
        Board.GameState=data.State is 17 or 20?data.State:1;
        Board.BoardHistory[1].AddRange(data.History);Board.BoardHistoryPosition[1]=data.HistoryPosition;
        Board.Random.SRand(data.Random);Board.SessionBaselineSeconds=data.Seconds;
        if(data.State==9)AdvanceLevel();
    }
}
