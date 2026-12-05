namespace Sexy;

public sealed partial class CBoardBej2State
{
    public int SelectionFrame; // +0x1c4
    public double PowerGemRotation,PowerGemOffset,PowerGemPhase; // +0x3498,+0x34a0,+0x34a8

    // Original GetImageById(0x272a + color) followed by rows*columns. These
    // values come from the target's atlas records, including its legacy IDs.
    private static readonly int[] PieceSpinFrames=[10,20,10,10,10,10,10,6,6,6,6];

    // Piece-effect section of ARMv7 DoUpdate 0x0007db78, entry 0x0007e4d8
    // through 0x0007e95c, with out-of-line branches retained. This is a section
    // of the update, not a substitute for the complete native state machine.
    public void UpdatePieceEffects(Func<int> systemRandom)
    {
        if(SelectedPiece is not null && (Tick&7)==0)
        {
            DirtyRequests++;SelectionFrame=unchecked(SelectionFrame+1);
        }
        bool powerGemSeen=false;
        for(int index=0;index<64;index++)
        {
            CPieceBej2? piece=Grid[index];if(piece is null)continue;
            bool delete=false;
            if(piece.EffectDelay>0)piece.EffectDelay=unchecked(piece.EffectDelay-1);
            else if(piece.EffectNum==1)
            {
                piece.EffectPercent+=.0175f;delete=piece.EffectPercent>1f;
            }
            else if(piece.EffectNum==2)
            {
                HyperFlashX=(int)piece.X;HyperFlashY=(int)piece.Y;
            }
            if(piece.Bombified)powerGemSeen=true;
            if(piece.Color==9)
            {
                if(piece.BombCountdown==1)
                {
                    piece.Int(0x68,systemRandom()%5-2);piece.Int(0x6c,systemRandom()%3-1);DirtyRequests++;
                }
                else if(piece.BombCountdown==0)
                {
                    piece.Int(0x68,systemRandom()%9-4);piece.Int(0x6c,systemRandom()%9-4);DirtyRequests++;
                }
            }
            else if(piece.Color==10)DirtyRequests++;
            if(piece.SparkleLife>0)
            {
                piece.SparkleLife=unchecked(piece.SparkleLife-1);
                if(piece.SparkleLife%5==0)
                {
                    piece.SparkleFrame=unchecked(piece.SparkleFrame+1);DirtyRequests++;
                }
            }
            if(piece.SpinFrame!=0 || (ReferenceEquals(SelectedPiece,piece) && piece.Color!=9))
            {
                if((Tick&3)==0)piece.SpinFrame=unchecked(piece.SpinFrame+1)%PieceSpinFrames[piece.Color];
                DirtyRequests++;
            }
            if(piece.ShineAnim)
            {
                piece.ShineFactor-=.012;
                if(piece.ShineFactor<0){piece.ShineAnim=false;DirtyRequests++;}
            }
            if(GameState==1 && ReferenceEquals(SelectedPiece,piece))
            {
                piece.ShineFactor+=.045;
                if(piece.ShineFactor>1)piece.ShineFactor=1;
                if(!piece.ShineAnim){piece.ShineAnim=true;piece.ShineAnimFrame=0;}
            }
            if(piece.ShineAnim)
            {
                piece.ShineAnimFrame+=.0625f;
                if(piece.ShineAnimFrame>=10f)piece.ShineAnimFrame-=10f;
                DirtyRequests++;
            }
            if(delete)
            {
                if(ReferenceEquals(SelectedPiece,piece))SelectedPiece=null;
                Grid[index]=null;
            }
        }
        if(powerGemSeen)
        {
            PowerGemRotation+=.015;if(PowerGemRotation>6.28318)PowerGemRotation-=6.28318;
            PowerGemPhase+=.006;if(PowerGemPhase>1)PowerGemPhase-=1;
            PowerGemOffset-=.004;
            if(PowerGemRotation<0)PowerGemRotation+=6.28318;
        }
    }
}
