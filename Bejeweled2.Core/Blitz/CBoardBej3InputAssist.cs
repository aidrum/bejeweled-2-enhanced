namespace Sexy;

public sealed partial class CBoardBej3State
{
    private readonly record struct InputRun(int Length,int Flame,int Multiplier,int Star);

    // Complete move-assistance0x8c3d8, compared with Live's MoveAssistedPiece.
    // Original input coordinates are the stored widget-space down coordinates;
    // the target does not subtract the board translation for its fuzz check.
    public CPieceBej3State? MoveAssistedPiece(CPieceBej3State? selected,CPieceBej3State? previous)
    {
        if(selected is null||selected.HasDetonatorOrScramble())return null;
        int flame=0,multi=0,star=0;
        if(BestInputSwap(selected,ref flame,ref multi,ref star)>=3||selected.IsFlagSet(2))return null;
        CPieceBej3State? best=null;int bestScore=0;
        for(int row=unchecked(selected.Row-1);row<=unchecked(selected.Row+1);row++)
        {
            if(unchecked((uint)row)>=8)continue;
            for(int col=unchecked(selected.Col-1);col<=unchecked(selected.Col+1);col++)
            {
                if(unchecked((uint)col)>=8||col==selected.Col&&row==selected.Row)continue;
                var candidate=Grid[row*8+col];
                if(candidate is null||ReferenceEquals(candidate,previous)||candidate.HasDetonatorOrScramble()||!PointInPiece(candidate,Int(0x10a8),Int(0x10ac),30))continue;
                flame=multi=star=0;if(candidate.IsFlagSet(2))return candidate;
                int length=BestInputSwap(candidate,ref flame,ref multi,ref star);
                if(length<=2)continue;
                int score=unchecked(multi*20+flame*6+star*13+length);
                if(bestScore<score){best=candidate;bestScore=score;}
            }
        }
        return best;
    }
    private int BestInputSwap(CPieceBej3State piece,ref int flame,ref int multi,ref int star)
    {
        // Original direction table0x2ac478: right, left, down, up.
        int first=EvaluateInputSwap(piece,1,0,ref flame,ref multi,ref star);
        int second=EvaluateInputSwap(piece,-1,0,ref flame,ref multi,ref star);
        int third=EvaluateInputSwap(piece,0,1,ref flame,ref multi,ref star);
        int maximum=first<second?second:first;maximum|=maximum>>31;maximum=maximum<third?third:maximum;
        int fourth=EvaluateInputSwap(piece,0,-1,ref flame,ref multi,ref star);
        // Stat refs retain the last qualifying evaluation's values, even if
        // another direction supplied the longest run. Do not couple them.
        return fourth<maximum?maximum:fourth;
    }

    // Complete original EvalGemSwap0x8bc14. Temporarily exchange grid pointers
    // without changing piece row/col fields, scan both rows then both columns,
    // and restore the original pointers. Later equal row/column wins a tie;
    // column stats overwrite row stats while their lengths are added.
    public int EvaluateInputSwap(CPieceBej3State piece,int dx,int dy,ref int flame,ref int multi,ref int star)
    {
        int col=piece.Col,row=piece.Row,toCol=unchecked(col+dx),toRow=unchecked(row+dy);
        if(unchecked((uint)toCol)>=8||unchecked((uint)toRow)>=8)return 0;
        int from=row*8+col,to=toRow*8+toCol;var original=Grid[from];var neighbor=Grid[to];
        if(neighbor is null)return 0;
        if(neighbor.IsFlagSet(2))
        {
            int count=0;foreach(var p in Grid)if(p is not null&&p.Color==piece.Color)
            {count=unchecked(count+1);if(piece.IsFlagSet(6))multi=unchecked(multi+1);if(piece.IsFlagSet(3))star=unchecked(star+1);if(piece.IsFlagSet(1))flame=unchecked(flame+1);}
            return count;
        }
        if(unchecked((uint)neighbor.Color)>=8&&!(Rare is not null&&neighbor.IsFlagSet(11)))return 0;
        Grid[from]=neighbor;Grid[to]=original;
        var rowA=InputLargestRun(row*8,1);var rowB=InputLargestRun(toRow*8,1);
        var colA=InputLargestRun(col,8);var colB=InputLargestRun(toCol,8);
        var horizontal=rowA.Length>rowB.Length?rowA:rowB;var vertical=colA.Length>colB.Length?colA:colB;
        int result=0;
        if(horizontal.Length>=3){result=horizontal.Length;flame=horizontal.Flame;star=horizontal.Star;multi=horizontal.Multiplier;}
        if(vertical.Length>=3){result=unchecked(result+vertical.Length);flame=vertical.Flame;star=vertical.Star;multi=vertical.Multiplier;}
        Grid[from]=original;Grid[to]=neighbor;return result;
    }
    private InputRun InputLargestRun(int start,int stride)
    {
        int previous=-1,count=0,longest=-1,flame=0,multi=0,star=0;InputRun best=new(-1,0,0,0);bool previousPrism=false;
        for(int i=0;i<8;i++)
        {
            var piece=Grid[start+i*stride];
            if(piece is null){previous=-1;flame=multi=star=0;continue;}
            int color=piece.Color;
            bool prism=Rare is not null&&piece.IsFlagSet(11);
            if(color<8&&color==previous||prism)
            {
                count=unchecked(count+1);
                if(piece.IsFlagSet(1))flame=unchecked(flame+1);else if(piece.IsFlagSet(3))star=unchecked(star+1);else if(piece.IsFlagSet(6))multi=unchecked(multi+1);
                if(longest<count){longest=count;best=new(count,flame,multi,star);}
            }
            else {previous=color;if(!previousPrism||count>2){count=1;flame=multi=star=0;}else count=2;}
            previousPrism=prism;
        }
        return best;
    }
}
