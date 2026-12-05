namespace Sexy;

public sealed partial class CBoardBej2State
{
    public CPieceBej2? SelectedPiece; // +0xe6c
    public int ClearedPieceCount;    // +0xd0

    // ARMv7 0x00067140. The virtual call at +0x1b0 is UpdateFallingPieces
    // (0x00079bf4), invoked after the clearing scan on every tick. Keep this
    // dependency explicit until the complete translated routine is connected.
    public void UpdateClearingPieces(Action updateFallingPieces)
    {
        bool finished=true;
        for(int row=0;row<8;row++)
        {
            for(int col=0;col<8;col++)
            {
                int index=row*8+col;
                CPieceBej2? piece=Grid[index];
                if(piece is null || piece.Byte(0x9c)==0)continue;
                if(Tick%3==0)
                {
                    int frame=unchecked(piece.Int(0xa0)+1);
                    piece.Int(0xa0,frame);
                    if(frame>5)
                    {
                        if(ReferenceEquals(SelectedPiece,piece))SelectedPiece=null;
                        ClearedPieceCount=unchecked(ClearedPieceCount+1);
                        Grid[index]=null;
                    }
                    DirtyRequests=unchecked(DirtyRequests+1);
                }
                // Native waits until the following tick even when the last
                // clearing object was destroyed during this scan.
                finished=false;
            }
        }
        updateFallingPieces();
        if(finished)ApplyGravityAndRefill();
    }
}
