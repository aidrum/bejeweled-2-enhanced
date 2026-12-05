namespace Sexy;

public sealed partial class CBoardBej3State
{
    private bool IsPieceSwapping(CPieceBej3State piece)
    {
        foreach(var swap in Swaps)
            if(!swap.IgnoreForFalling&&(piece==swap.First||piece==swap.Second))return true;
        return false;
    }

    // Inlined native predicate in0x8e9f8. Falling velocity itself is not tested.
    private bool WillPieceBeStill(CPieceBej3State piece)=>!piece.Matching&&!IsPieceSwapping(piece)&&
        piece.CanMatch&&piece.ExplodeDelay==0&&piece.DestPct.GetOutVal()==0d&&!piece.IsFlagSet(19);

    // Complete native FindMove0x8e9f8. Target has six arguments: Live's extra
    // include-piece argument is not read. Temporary grid exchanges do not
    // change piece positions. Neighbor order is recovered from0x2ac5b0.
    public bool FindMove(int[]? coords,int moveNumber,bool horizontal,bool vertical,bool reverse=false)
    {
        ReadOnlySpan<int> dx=[1,-1,0,0],dy=[0,0,1,-1];
        int found=0;
        for(int row=reverse?7:0;row!=(reverse?-1:8);row+=reverse?-1:1)for(int col=0;col<8;col++)
        {
            var original=Grid[row*8+col];if(original is null||!WillPieceBeStill(original))continue;
            for(int direction=0;direction<4;direction++)
            {
                int x=col+dx[direction],y=row+dy[direction];if(x<0||x>=8||y<0||y>=8)continue;
                var other=Grid[y*8+x];if(other is null)continue;
                bool valid=original.IsFlagSet(2);
                if(other.Color!=-1&&WillPieceBeStill(other))
                {
                    Grid[row*8+col]=other;Grid[y*8+x]=original;
                    int left=col,right=col,up=row,down=row;
                    while(left>0&&Grid[row*8+left-1] is {} p&&p.Color==other.Color&&WillPieceBeStill(p))left--;
                    while(right<7&&Grid[row*8+right+1] is {} p&&p.Color==other.Color&&WillPieceBeStill(p))right++;
                    while(up>0&&Grid[(up-1)*8+col] is {} p&&p.Color==other.Color&&WillPieceBeStill(p))up--;
                    // Original downward arm checks matching alone, unlike the
                    // other three arms. Preserve that directional asymmetry.
                    while(down<7&&Grid[(down+1)*8+col] is {} p&&p.Color==other.Color&&!p.Matching)down++;
                    Grid[row*8+col]=original;Grid[y*8+x]=other;
                    if((right-left>=2&&horizontal)||(down-up>=2&&vertical))valid=true;
                }
                if(!valid)continue;
                if(found==moveNumber)
                {
                    if(coords!=null){coords[0]=col;coords[1]=row;coords[2]=x;coords[3]=y;}
                    return true;
                }
                found=unchecked(found+1);
            }
        }
        return false;
    }
}
