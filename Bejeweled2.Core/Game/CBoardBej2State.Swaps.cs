namespace Sexy;

public sealed partial class CBoardBej2State
{
    public bool MirroredInput;                 // +0xe08
    public byte LastMove;                      // +0xe1c
    public bool MoveStarted;                   // +0x3a68
    public bool RepeatedMove;                  // +0x33cc
    public int PreviousMoveX=-1,PreviousMoveY;  // +0x33d0,+0x33d4
    public int PreviousMoveToX,PreviousMoveToY;// +0x33d8,+0x33dc
    public bool HyperSwap;                     // +0xe88
    public CPieceBej2? SwapPieceA,SwapPieceB;   // +0xe8c,+0xe90
    public int SwapStep,SwapAngle;             // +0xe94,+0xe98
    public int SwapCenterX,SwapCenterY;         // +0xe9c,+0xea0
    public bool FieldE70;                      // +0xe70
    public int FieldE7C,FieldE80,FieldE84;
    public int HyperTargetColor;               // +0x334c
    public int HyperFlashTime,HyperFlashX,HyperFlashY,HyperFlashStep; // +0xd28..+0xd34
    public List<int> StoppedSounds {get;}=[];   // App::StopSample requests.
    public bool MoveTreeHints;                 // +0xe14
    public int MoveTreeHintCount;              // +0xe18
    public int MoveTreeNode=-1;                // +0xe0c
    public int MoveTreeStep;                   // +0xe20
    public List<(byte Count,int Start)> MoveTreeNodes {get;}=[]; // +0xdf8
    public List<uint> MoveTreeEdges {get;}=[];  // +0xdec, packed move + successor.

    // ARMv7 0x00067bb4. Input direction is supplied by the original input
    // routine, including its axis/threshold decisions. History is taken before
    // any gem mutations; BeginPairSwap is the target's 0x00067244 call.
    public bool BeginSwap(CPieceBej2 piece,int dx,int dy)
    {
        if(dx==0 && dy==0)return false;
        int x=piece.Col,y=piece.Row,nx=unchecked(x+dx),ny=unchecked(y+dy);
        RepeatedMove=(x==PreviousMoveX && y==PreviousMoveY && nx==PreviousMoveToX && ny==PreviousMoveToY) ||
            (x==PreviousMoveToX && y==PreviousMoveToY && nx==PreviousMoveX && ny==PreviousMoveY);
        PreviousMoveX=-1;
        if(nx<0 || nx>7 || ny<0 || ny>7)return false;
        int move=(x|(y<<3))&255;
        if(dx>=0)move|=dy<0?0x40:dx==0?0xc0:0x80;
        if(MirroredInput)
        {
            int direction=move>>6;
            int flipped=direction==0?0x80:direction==2?0:direction<<6;
            move=(move&0x38)|(7-(move&7))|flipped;
        }
        LastMove=unchecked((byte)move);
        RecordBoardSnapshot();
        MoveStarted=true;
        if(Grid[ny*8+nx] is {} other) {BeginPairSwap(piece,other);return true;}
        HyperSwap=false;
        piece.Int(0xa8,0);
        SwapPieceA=piece;SwapPieceB=null;SwapAngle=0;
        SwapCenterX=(int)((nx*40f)+piece.X)/2;
        SwapCenterY=(int)((ny*40f)+piece.Y)/2;
        piece.Int(0x84,dx);piece.Int(0x88,dy);
        SetSwapOffsets(piece);
        GameState=2;
        ProbeSwapMatch();
        return true;
    }

    // ARMv7 0x00067244. Hypercubes activate before swap animation begins.
    public void BeginPairSwap(CPieceBej2 a,CPieceBej2 b)
    {
        HyperSwap=false;
        if(Math.Abs(unchecked(a.Row-b.Row))+Math.Abs(unchecked(a.Col-b.Col))!=1)
        {
            SoundEvents.Add(new("SOUND_BAD",0));return;
        }
        if(!DisableMatches && (a.Color==10 || b.Color==10))
        {
            CPieceBej2 hyper=a.Color==10?a:b, target=a.Color==10?b:a;
            FieldEC=0;
            SoundEvents.Add(new("SOUND_ELECTRO_START",0));
            ApplyGravityAndRefill();
            AdvanceMoveTree();
            HyperTargetColor=target.Color;
            target.Byte(0x2c,1);target.Int(0x30,0);
            hyper.Int(0xb8,1);hyper.Int(0xc0,0);hyper.Int(0xbc,35);
            HyperFlashTime=15;HyperFlashX=(int)target.X;HyperFlashY=(int)target.Y;HyperFlashStep=0;
            target.Int(0xc0,0);target.Int(0xb8,2);target.Int(0xbc,15);
            HyperSwap=true;
        }
        else if(FieldE70 && a.Col==FieldE7C && a.Row==FieldE80 && b.Col==FieldE84 && a.Row==b.Row)
        {
            FieldE70=false;StoppedSounds.Add(0x1b);
        }
        a.Int(0xa8,0);b.Int(0xa8,0);
        SwapPieceB=b;SwapPieceA=a;SwapAngle=0;
        SwapCenterX=(int)(a.X+b.X)/2;SwapCenterY=(int)(a.Y+b.Y)/2;
        a.Int(0x84,unchecked(b.Col-a.Col));a.Int(0x88,unchecked(b.Row-a.Row));
        b.Int(0x84,unchecked(a.Col-b.Col));b.Int(0x88,unchecked(a.Row-b.Row));
        SetSwapOffsets(a);SetSwapOffsets(b);
        GameState=2;
        if(!HyperSwap)ProbeSwapMatch();
    }

    private void SetSwapOffsets(CPieceBej2 piece)
    {
        piece.Int(0x7c,unchecked((int)piece.X-SwapCenterX));
        piece.Int(0x80,unchecked((int)piece.Y-SwapCenterY));
        piece.Int(0x5c,Tick);
    }

    // The same unrolled whole-grid rejection scan appears in both swap setup
    // functions. Temporary pointer moves must not update piece coordinates.
    private void ProbeSwapMatch()
    {
        if(SwapPieceA is not {} a){GameState=3;return;}
        CPieceBej2? b=SwapPieceB;
        int aFrom=a.Row*8+a.Col,aTo=(a.Row+a.Int(0x88))*8+a.Col+a.Int(0x84);
        int bFrom=b is null?0:b.Row*8+b.Col,bTo=b is null?0:(b.Row+b.Int(0x88))*8+b.Col+b.Int(0x84);
        Grid[aFrom]=null;if(b is not null)Grid[bFrom]=null;
        Grid[aTo]=a;if(b is not null)Grid[bTo]=b;
        bool match=HasInitialMatch();
        Grid[aTo]=null;if(b is not null)Grid[bTo]=null;
        Grid[aFrom]=a;if(b is not null)Grid[bFrom]=b;
        if(!match)GameState=3;
    }

    // Shared packed-tree traversal in 0x00067244 and 0x000782fc. This data is
    // legacy puzzle bookkeeping, retained without exposing that absent mode.
    private void AdvanceMoveTree()
    {
        if(MoveTreeNode==-1)return;
        var node=MoveTreeNodes[MoveTreeNode];
        if(node.Count==0){MoveTreeNode=-1;MoveTreeHintCount=0;MoveTreeStep=0;return;}
        int direction=LastMove>>6;
        // Encoded-move table at 0x002ac2c0 differs from the legal-move scan.
        NativePoint delta=direction switch {0=>new(-1,0),1=>new(0,-1),2=>new(1,0),_=>new(0,1)};
        byte reversed=unchecked((byte)(((LastMove&7)+delta.X)|((direction^2)<<6)|((delta.Y+((LastMove&63)>>3))*8)));
        uint edge=0;bool found=false;
        for(int i=0;i<node.Count;i++)
        {
            edge=MoveTreeEdges[node.Start+i];
            if((edge&255)==LastMove || (edge&255)==reversed){found=true;break;}
        }
        if(!found){MoveTreeNode=-1;MoveTreeHintCount=0;MoveTreeStep=0;return;}
        MoveTreeNode=(int)(edge>>8);
        MoveTreeHintCount=MoveTreeHints && MoveTreeNode!=-1?Math.Min((int)MoveTreeNodes[MoveTreeNode].Count,64):0;
        MoveTreeStep=0;
    }
}
