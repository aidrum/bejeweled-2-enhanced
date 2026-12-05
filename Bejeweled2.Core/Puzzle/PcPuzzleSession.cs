namespace Sexy;

// PC Puzzle controller0x5a5f29/0x5a9ced/0x599f3c/0x5a95cf/0x5a96f9,
// bound to the already translated shared Bejeweled2 board. Mobile coordinates
// and presentation services remain separate from puzzle data and state.
public sealed class PcPuzzleSession
{
    public CBoardBej2State Board {get;}
    public bool Solved=>Board.GameState==16;
    public bool Stuck=>Board.GameState==17;
    public bool Busy=>Board.GameState is not (1 or 16 or 17);
    public bool CanUndo=>Board.BoardHistoryPosition[1]+1<Board.BoardHistory[1].Count;
    public bool HasSolution {get;}
    public event Action<bool>? Settled;
    public event Action<OriginalDialogRequest>? DialogRequested;
    public Action? WhirlpoolUpdate;
    public Action<int>? ReplacePuzzle;
    private readonly BoardUpdateCadence cadence=new();
    private readonly BoardUpdateCalls calls;
    private int mouseX,mouseY;

    public PcPuzzleSession(PcPuzzleDefinition puzzle,PcPuzzleSolution? solution,uint seed,MTRand global,
        Func<int> systemRandom,Action<string> music,CBoardBej2State? existingBoard=null)
    {
        Board=existingBoard??new(new MTRand(seed),global){PuzzleMode=true,ClassicMode=false,FieldB8=1,GameState=1,
            Field3494=1,GemShowPercent=1,PauseFade=1,GoAnnounceDelay=0,LevelAnnounceDelay=0};
        puzzle.Populate(Board);solution?.Apply(Board);HasSolution=Board.MoveTreeHints;
        void Detonate(int x,int y)=>Board.DetonatePower(x,y,systemRandom);
        bool Resolve()=>Board.ResolveMatches(Detonate);
        var falling=new BoardFallingCalls(Detonate,Resolve,()=>{},()=>{},()=>Board.MouseDrag(mouseX,mouseY,false))
        {PuzzleSettled=()=>Settled?.Invoke(Solved)};
        void Fall()=>Board.UpdateFallingPieces(falling);
        var states=new BoardStateCalls(Fall,()=>Board.UpdateSwapAnimation(Resolve),()=>Board.UpdateClearingPieces(Fall),
            ()=>{},()=>WhirlpoolUpdate?.Invoke(),()=>{},()=>{});
        calls=new(new(()=>false,_=>{},()=>{},()=>{},Board.UpdateBackground,()=>Board.Tick=unchecked(Board.Tick+1)),
            new(()=>{},()=>{},()=>{},()=>{},_=>{},music),states,systemRandom,0,()=>{},()=>false,()=>false,()=>{},()=>{},
            ()=> (ReplacePuzzle??throw new InvalidOperationException("Puzzle replacement service is required."))(Board.HintRow),()=>{});
    }
    public void Update()=>Board.Update(cadence,()=>Board.DoUpdate(calls));
    public void MouseDown(int x,int y,int clicks,bool smart)
    {if(Board.HintRow!=-1)return;mouseX=x;mouseY=y;Board.MouseDown(x,y,clicks,r=>DialogRequested?.Invoke(r),smart);}
    public void MouseDrag(int x,int y,bool smart){if(Board.HintRow!=-1)return;mouseX=x;mouseY=y;Board.MouseDrag(x,y,smart);}
    public void MouseUp()=>Board.MouseUp();

    // PC0x599d97/0x599f3c retains tree order, removes reverse duplicates,
    // cycles hints, and highlights both gems (or an arrow into an empty cell).
    public byte[] HintMoves()
    {
        if(!Board.MoveTreeHints||Board.MoveTreeNode<0)return [];
        var node=Board.MoveTreeNodes[Board.MoveTreeNode];var seen=new bool[256];var moves=new List<byte>();
        for(int i=0;i<Math.Min((int)node.Count,64);i++)
        {
            byte move=unchecked((byte)Board.MoveTreeEdges[node.Start+i]);var delta=Direction(move);
            byte reverse=unchecked((byte)(((move&7)+delta.X)|((((move>>3)&7)+delta.Y)<<3)|(((move>>6)^2)<<6)));
            if(seen[move]||seen[reverse])continue;seen[move]=true;moves.Add(move);
        }
        return moves.ToArray();
    }
    public bool ShowHint()
    {
        Board.HintUseCount++;
        foreach(var p in Board.Grid)if(p is not null){p.SparkleLife=0;p.SparkleFrame=0;}
        byte[] moves=HintMoves();if(moves.Length==0)return false;
        byte move=moves[Board.MoveTreeStep++%moves.Length];var d=Direction(move);int x=move&7,y=(move>>3)&7;
        if(Board.MirroredInput){x=7-x;d=new(-d.X,d.Y);}
        var a=Board.Grid[y*8+x];var b=Board.Grid[(y+d.Y)*8+x+d.X];
        foreach(var p in new[]{a,b})if(p is not null){p.SpinFrame=1;p.SparkleLife=290;p.SparkleFrame=0;p.Int(0xb0,0);p.Int(0xb4,0);}
        if(b is null&&a is not null){a.Int(0xb0,d.X);a.Int(0xb4,d.Y);}
        return true;
    }
    public static NativePoint Direction(byte move)=>(move>>6) switch{0=>new(-1,0),1=>new(0,-1),2=>new(1,0),_=>new(0,1)};
    public bool PlayEncodedMove(byte move)
    {
        if(Board.GameState!=1||Board.HintRow!=-1)return false;
        int x=move&7,y=(move>>3)&7;var d=Direction(move);var a=Board.Grid[y*8+x];
        if(Board.MirroredInput){x=7-x;d=new(-d.X,d.Y);a=Board.Grid[y*8+x];}
        if(a is not null)return Board.BeginSwap(a,d.X,d.Y);
        var b=Board.Grid[(y+d.Y)*8+x+d.X];return b is not null&&Board.BeginSwap(b,-d.X,-d.Y);
    }
    public bool Undo()
    {
        if(!CanUndo)return false;
        int at=++Board.BoardHistoryPosition[1];Restore(Board.BoardHistory[1][at]);return true;
    }
    public bool UndoToSolvable()
    {
        bool undone=false;while(HintMoves().Length==0&&HasSolution&&CanUndo){undone|=Undo();}
        return undone;
    }
    // PC snapshot0x594e35/0x59b957 matches shared iOS0x62ec0 layout;
    // colors have already crossed the explicit PC/mobile ID boundary.
    public void Restore(byte[] bytes)
    {
        using var stream=new MemoryStream(bytes,false);using var reader=new BinaryReader(stream);
        Board.Score=Board.DisplayedScore=reader.ReadInt32();Board.MoveTreeHints=reader.ReadByte()!=0;
        Board.MoveTreeHintCount=reader.ReadInt16();Board.MoveTreeNode=reader.ReadInt16();Board.MoveTreeStep=reader.ReadByte();
        for(int i=0;i<64;i++)
        {
            int color=reader.ReadByte();if(color==255){Board.Grid[i]=null;continue;}
            if(color>10||color==7)throw new InvalidDataException("Invalid puzzle snapshot gem.");
            var p=new CPieceBej2{Color=color,Col=i%8,Row=i/8,X=i%8*40,Y=i/8*40,Bombified=reader.ReadByte()!=0};
            if(color==9)p.BombCountdown=reader.ReadByte();Board.Grid[i]=p;
        }
        if(stream.Position!=stream.Length)throw new InvalidDataException("Unexpected puzzle snapshot tail.");
        if(Board.MoveTreeNode< -1||Board.MoveTreeNode>=Board.MoveTreeNodes.Count||Board.MoveTreeHintCount is <0 or >64)
            throw new InvalidDataException("Invalid puzzle snapshot tree state.");
        Board.SelectedPiece=Board.SwapPieceA=Board.SwapPieceB=null;Board.Particles.Clear();Board.ExplosionFlashes.Clear();
        Board.LightningBolts.Clear();Board.ExplosionRings.Clear();Board.ScoreTexts.Clear();Board.BoardTextRequests.Clear();Board.ScoreEffects.Clear();
        Board.GameState=1;Board.GameOver=false;Board.FallingPauseTicks=0;Board.HintRow=-1;Board.Field3459=false;
        Board.GemShowPercent=1;Board.MoveStarted=false;Board.FieldE70=false;Board.PointerHeld=false;
    }
}
