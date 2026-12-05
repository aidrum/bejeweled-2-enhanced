namespace Sexy;

public sealed partial class CBoardBej3State
{
    // Original GetColAt0x89f00/GetRowAt0x89e34, not C# truncating division
    // for negative coordinates. Both native dimensions cover [0,320).
    public static int InputCellAt(int coordinate)=>coordinate>=0&&coordinate<320?coordinate/40:-1;

    // Complete MouseDown0x909c0. Input coordinates are widget coordinates;
    // native board translation is removed here, not by the platform adapter.
    public void MouseDown(int x,int y,Action<uint> playSample,Action<BlitzMatchSound> playPanned,bool smartSelection=true)
    {
        if(Byte(0x1078)!=0||Float(0x1080)>.5f){Byte(0x1078,0);return;}
        if(Int(0xd84)!=0||GameOverCount!=0||Int(0x1bc)>0)return;
        if(UpdateGameDuration()!=0&&UpdateGameRemaining()==0)return;
        foreach(var p in Grid)if(p is not null&&(p.IsFlagSet(7)||p.IsFlagSet(8))&&p.Int(0x214)==0)return;
        if(Byte(0x10b8)!=0)return;
        Byte(0x10a4,1);Int(0x10a8,x);Int(0x10ac,y);
        int localX=unchecked(x-Int(0x100)),localY=unchecked(y-Int(0x104));
        int col=InputCellAt(localX),row=InputCellAt(localY);
        if(col==-1||row==-1){SelectedPiece=null;return;}
        var previous=InputSelectedPiece();CPieceBej3State? hit=null;
        foreach(var p in Grid)if(p is not null&&ContainsInputPoint(p,localX,localY)){hit=p;break;}
        if(hit is null)
        {
            // Native grid fallback deselects the old highlight and returns
            // immediately if that grid slot is occupied, without selecting it.
            if(Grid[row*8+col] is not null){ClearInputHighlight(previous);return;}
        }
        else
        {
            col=hit.Col;row=hit.Row;
            if(ReferenceEquals(hit,previous)&&Byte(0x1159)==0)SelectedPiece=null;
            else
            {
                // Host preference bypasses only native nearby-match assistance.
                if(smartSelection&&Byte(0x1159)==0&&MoveAssistedPiece(hit,previous) is {} assisted)
                {hit=assisted;col=hit.Col;row=hit.Row;}
                Int(0x1c4,0);SelectedPiece=hit;
                int panX=unchecked(SignedFloatWord(hit.X)+20);
                playPanned(new(0x2f63e8,0,MatchingPan(panX)));
            }
        }
        if(ReferenceEquals(hit,previous)){ClearInputHighlight(previous);return;}
        if(previous is null)
        {
            if(hit is null)return;
            if(!hit.HasDetonatorOrScramble())
            {hit.Byte(0x210,1);hit.CurveAt(0xec).SetConstant(1);playSample(0x2f63e8);return;}
            if(LightningStorms.Count==0&&IsSwapLegal(hit,row,col))QueueInputSwap(hit,row,col);
            return;
        }
        if(LightningStorms.Count!=0)return;
        if(IsSwapLegal(previous,row,col)){QueueInputSwap(previous,row,col);return;}
        ClearInputHighlight(previous);
        if(hit is not null){hit.Byte(0x210,1);hit.CurveAt(0xec).SetConstant(1);}
    }

    // Complete MouseDrag0x90658. Target threshold is18.75, not Live's40.
    // The native base MouseDrag0x169940 is empty. Exact diagonals go vertical;
    // a negative INT_MIN absolute result retains original signed wrap.
    public void MouseDrag(int x,int y,Action<uint> playSample)
    {
        if(Byte(0x10a4)==0||SelectedPiece is null)return;
        var selected=InputSelectedPiece();int dx=unchecked(x-Int(0x10a8)),dy=unchecked(y-Int(0x10ac));
        int ax=InputAbs(dx),ay=InputAbs(dy);if((double)ax<18.75d&&(double)ay<18.75d)return;
        if(selected is null)return;
        if(Byte(0x1159)!=0&&selected.Flags==0)
        {
            if(ay<ax){if(dx>0)Flameify(selected,playSample);else if(dx!=0)StarGemify(selected,playSample);return;}
            if(dy>0&&Level<=6)
            {RemoveGemFromBatch(selected);RemoveFontBatchPiece(selected);selected.ClearFlags();selected.Matching=false;selected.Int(0x16c,25);selected.SetFlag(6);Level=unchecked(Level+1);}
            else if(dy<0)Hypergemify(selected,playSample);
            return;
        }
        int col=selected.Col,row=selected.Row;
        if(ay<ax)
        {if(dx>0&&col<7)col=unchecked(col+1);else if(dx<0&&col>0)col=unchecked(col-1);else return;}
        else
        {if(dy>0&&row<7)row=unchecked(row+1);else if(dy<0&&row>0)row=unchecked(row-1);else return;}
        if(IsSwapLegal(selected,row,col))QueueInputSwap(selected,row,col);
    }

    // Complete MouseUp0x8f894. Normal release only clears the held byte.
    // Unlike Live, there is no mouseWentDownOnSelected deselection path.
    public void MouseUp(int x,int y,Action<uint> playSample)
    {
        Byte(0x10a4,0);if(Byte(0x1159)==0)return;
        int localX=unchecked(x-Int(0x100)),localY=unchecked(y-Int(0x104));CPieceBej3State? hit=null;
        foreach(var p in Grid)if(p is not null&&ContainsInputPoint(p,localX,localY)){hit=p;break;}
        if(hit is null||!ReferenceEquals(hit,SelectedPiece))return;
        if(hit.Flags==0)
        {
            if(unchecked((uint)hit.Color)>=7)return;
            if(hit.Color!=6){hit.Color=unchecked(hit.Color+1)%7;return;}
            playSample(0x2f6368);
            if(!hit.IsFlagSet(16)){hit.ClearFlags();hit.SetFlag(16);hit.Color=0;hit.Int(0x16c,25);}
            else hit.Int(0x214,Math.Min(unchecked(hit.Int(0x214)+1),3));
            hit.Int(0x214,3);return;
        }
        if(hit.IsFlagSet(2))hit.Color=hit.Int(0x1fc);
        RemoveGemFromBatch(hit);RemoveFontBatchPiece(hit);hit.ClearFlags();hit.Matching=false;hit.Int(0x16c,25);
    }

    // GetSelectedPiece logic is inlined into press/drag and also used by the
    // native UI: detonator/scramble buttons are not kept as selected gems.
    private CPieceBej3State? InputSelectedPiece()
    {if(SelectedPiece?.HasDetonatorOrScramble()==true)SelectedPiece=null;return SelectedPiece;}
    private static void ClearInputHighlight(CPieceBej3State? piece)
    {if(piece is null)return;piece.Byte(0x210,0);piece.CurveAt(0xec).SetConstant(0);}
    private void QueueInputSwap(CPieceBej3State piece,int row,int col)
    {var move=new CEffectState(0x14);move.Int(0,Tick);move.Int(4,piece.Id);move.Int(8,row);move.Int(12,col);move.Byte(16,0);move.Byte(17,1);QueuedMoves.Add(move);}
    private static int InputAbs(int value)=>unchecked((value^(value>>31))-(value>>31));
    private static bool ContainsInputPoint(CPieceBej3State piece,int x,int y)=>
        (float)x>=piece.X&&(float)y>=piece.Y&&(float)x<piece.X+40f&&(float)y<piece.Y+40f;

    // Board::PointInPiece0x1078c tests these nine samples in this order; it
    // does not replace them with an expanded rectangle intersection.
    public static bool PointInPiece(CPieceBej3State piece,int x,int y,int fudge)=>
        ContainsInputPoint(piece,x,y)||
        ContainsInputPoint(piece,unchecked(x-fudge),unchecked(y-fudge))||
        ContainsInputPoint(piece,x,unchecked(y-fudge))||
        ContainsInputPoint(piece,unchecked(x+fudge),unchecked(y-fudge))||
        ContainsInputPoint(piece,unchecked(x+fudge),y)||
        ContainsInputPoint(piece,unchecked(x+fudge),unchecked(y+fudge))||
        ContainsInputPoint(piece,x,unchecked(y+fudge))||
        ContainsInputPoint(piece,unchecked(x-fudge),unchecked(y+fudge))||
        ContainsInputPoint(piece,unchecked(x-fudge),y);
}
