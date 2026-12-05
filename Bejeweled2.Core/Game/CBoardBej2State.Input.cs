namespace Sexy;

public sealed partial class CBoardBej2State
{
    public int MouseDownX,MouseDownY; // +0x3438,+0x343c
    public bool InTutorialMode;      // +0xc5
    public bool EditSpecialGems;     // +0x3a69, original developer-only path.

    // ARMv7 0x0006966c. The original chooses vertical movement on an exact
    // diagonal tie and clears selection even when the resulting swap is invalid.
    public void MouseDrag(int x,int y,bool smartSelection=true)
    {
        CPieceBej2? piece=SelectedPiece;
        if(!PointerHeld || piece is null || GameState!=1 || InTutorialMode)return;
        int dx=unchecked(x-MouseDownX),dy=unchecked(y-MouseDownY);
        if(GravityInverted)dy=unchecked(-dy);
        int absX=NativeAbs(dx),absY=NativeAbs(dy);
        if(EditSpecialGems)
        {
            if(absX>=24)
            {
                piece.Shrinking=false;piece.LastGemType=piece.Color;piece.Color=10;piece.ChangedTick=Tick;
                HyperCreatedCount=unchecked(HyperCreatedCount+1);
            }
            else if(absY>=24)
            {
                piece.Shrinking=false;piece.Bombified=true;piece.BombifyTick=Tick;FieldE69=false;
                PowerCreatedCount=unchecked(PowerCreatedCount+1);
            }
            return;
        }
        if(absX<24 && absY<24)return;
        if(absX>=24 && absY<absX)TrySwapWithInputAssist(dx<1?-1:1,0,smartSelection);
        else TrySwapWithInputAssist(0,dy<1?-1:1,smartSelection);
        SelectedPiece=null;
        DirtyRequests=unchecked(DirtyRequests+1);
    }

    // ARMv7 0x00068338. If the selected gem cannot form a set in the requested
    // direction, scan its 3x3 neighborhood in row/column order. Live's leftover
    // piece hit test supplies the same nine-point 30-pixel fuzz check used here.
    public void TrySwapWithInputAssist(int dx,int dy,bool smartSelection=true)
    {
        CPieceBej2 selected=SelectedPiece!;
        // Port preference: preserve the actual selected gem for drag swaps too.
        if(!smartSelection){BeginSwap(selected,dx,dy);return;}
        if(SwapMatchLength(selected,dx,dy)>=3){BeginSwap(selected,dx,dy);return;}
        CPieceBej2? best=null;int bestLength=-1;
        for(int row=selected.Row-1;row<=selected.Row+1;row++)
        {
            for(int col=selected.Col-1;col<=selected.Col+1;col++)
            {
                if(row<0 || row>=8 || col<0 || col>=8)continue;
                CPieceBej2? candidate=Grid[row*8+col];
                if(candidate is null || !candidate.ContainsPoint(MouseDownX,MouseDownY,30))continue;
                int length=SwapMatchLength(candidate,dx,dy);
                if(length>=3 && length>bestLength){best=candidate;bestLength=length;}
            }
        }
        if(best is not null){SelectedPiece=best;selected=best;}
        BeginSwap(selected,dx,dy);
    }

    private int SwapMatchLength(CPieceBej2 piece,int dx,int dy)
    {
        int col=piece.Col,row=piece.Row,nx=unchecked(col+dx),ny=unchecked(row+dy);
        if(nx<0 || nx>=8 || ny<0 || ny>=8)return -1;
        int from=row*8+col,to=ny*8+nx;
        CPieceBej2? target=Grid[to];
        if(piece.Color==10)return target is null?-1:100;
        if(target is null || target.Color>=7)return -1;
        CPieceBej2? original=Grid[from];
        Grid[from]=target;Grid[to]=original;
        int longest=Math.Max(Math.Max(LongestEqualRun(row*8,1),LongestEqualRun(ny*8,1)),
            Math.Max(LongestEqualRun(col,8),LongestEqualRun(nx,8)));
        Grid[from]=original;Grid[to]=target;
        return longest;
    }

    // Repetition of four unrolled scans in 0x00068338: isolated singleton gems
    // do not update the maximum, and nulls only reset the previous color.
    private int LongestEqualRun(int start,int stride)
    {
        int previous=-1,count=0,longest=-1;
        for(int i=0;i<8;i++)
        {
            CPieceBej2? piece=Grid[start+i*stride];
            if(piece is null){previous=-1;continue;}
            int color=piece.Color;
            if(color<7 && color==previous){count++;longest=Math.Max(longest,count);}
            else count=1;
            previous=color;
        }
        return longest;
    }
    private static int NativeAbs(int value)=>value<0?unchecked(-value):value;
}
