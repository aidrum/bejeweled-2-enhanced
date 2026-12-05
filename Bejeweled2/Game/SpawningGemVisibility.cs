namespace Sexy;
internal static class SpawningGemVisibility
{
    public static bool Visible(CBoardBej2State board,CPieceBej2 piece)
    {
        if(board.GameState!=0||piece.Y is >=0 and <320)return true;
        return board.FieldB8==1&&board.FallingPauseTicks==0&&piece.Float(0x1c)!=0;
    }
    public static bool Visible(CBoardBej3State board,CPieceBej3State piece)
    {
        if(piece.Y>=0)return true;
        return board.Int(0xb8)==1&&board.Int(0xda4)==0&&piece.FallVelocity!=0;
    }
}
