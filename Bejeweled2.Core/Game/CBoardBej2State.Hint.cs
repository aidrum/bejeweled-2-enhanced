namespace Sexy;

public sealed partial class CBoardBej2State
{
    // Ordinary, non-Puzzle path of native 0x00077570. The target searches
    // row/column/direction order (right,left,down,up), swaps grid pointers only,
    // and marks the first valid destination with a 290-tick sparkle. This is
    // deliberately separate from the input assistance's global longest scan.
    public void ShowHint(Action<string> removeOverlay)
    {
        if(PuzzleMode)throw new InvalidOperationException("Puzzle hint path is excluded.");
        if(InTutorialMode || GameState==18 || PauseCount!=0)return;
        if(HasFirstLevelOverlay){removeOverlay("first");HasFirstLevelOverlay=false;}
        if(HasSecondLevelOverlay){removeOverlay("second");HasSecondLevelOverlay=false;}
        if(GameState!=1)return;
        if(MoveStarted)
        {
            MoveStarted=false;Score=Math.Max(unchecked(Score-(int)(ScoreMultiplier*50.0)),0);
        }
        for(int row=0;row<8;row++)for(int col=0;col<8;col++)
        {
            int from=row*8+col;CPieceBej2? original=Grid[from];
            foreach(NativePoint d in NeighborDirections)
            {
                int x=unchecked(col+d.X),y=unchecked(row+d.Y);
                if(unchecked((uint)x)>7 || unchecked((uint)y)>7)continue;
                int to=y*8+x;CPieceBej2? target=Grid[to];
                bool valid=original?.Color==10 && target is not null;
                if(target is not null && target.Color<7)
                {
                    Grid[from]=target;Grid[to]=original;
                    int left=col,right=col,top=row,bottom=row,color=target.Color;
                    while(left>0 && Grid[row*8+left-1] is {} p && p.Color==color)left--;
                    while(right<7 && Grid[row*8+right+1] is {} p && p.Color==color)right++;
                    while(top>0 && Grid[(top-1)*8+col] is {} p && p.Color==color)top--;
                    while(bottom<7 && Grid[(bottom+1)*8+col] is {} p && p.Color==color)bottom++;
                    Grid[from]=original;Grid[to]=target;
                    valid|=right-left>=2 || bottom-top>=2;
                }
                if(!valid)continue;
                target!.SparkleLife=290;target.SparkleFrame=0;
                target.Int(0xb0,0);target.Int(0xb4,0);target.Int(0xa4,1);
                FieldEC=0;return;
            }
        }
        FieldEC=0;
    }
}
