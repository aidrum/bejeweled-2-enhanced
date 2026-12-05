namespace Sexy;

public sealed partial class CBoardBej2State
{
    public bool HighlightWave; // +0x1c8
    public float HighlightWavePosition; // +0x1cc
    private static readonly int[] ShineDirections=[0,4,8,2,6,3,7,8,1,5]; // 0x002ac0d0
    private static readonly NativePoint[] ShineNeighbors=
        [new(0,-1),new(-1,-1),new(-1,0),new(-1,1),new(0,1),new(1,1),new(1,0),new(1,-1),new(0,0)]; // 0x002ac088

    // CBoardBej2::Draw 0x00074808, lighting preparation 0x00074af4..0x00074e38
    // (continues at 0x0007585c after the two preparation loops).
    // Native Draw mutates the nine highlight floats before issuing any gems.
    // The encompassing renderer supplies its native sorted piece sequence.
    public void PreparePieceLighting(IReadOnlyList<CPieceBej2> orderedPieces)
    {
        foreach(CPieceBej2 piece in orderedPieces)
        {
            for(int i=0;i<9;i++)piece.Float(0x34+i*4,0f);
            if(HighlightWave)
            {
                float wave=1f-Math.Abs(HighlightWavePosition-unchecked(piece.Col+piece.Row)*.0625f)*9f;
                if(wave>0f){piece.Float(0x40,wave*.8f);piece.Float(0x50,wave*.6f);piece.Float(0x54,wave*.6f);}
            }
        }
        foreach(CPieceBej2 piece in orderedPieces)
        {
            if(piece.Byte(0x2c)!=0)piece.Float(0x54,(float)(Math.Abs(Math.Sin(piece.Float(0x30)*15f))*.60000002384185791));
            if(!piece.ShineAnim)continue;
            int frame=(int)piece.ShineAnimFrame;
            float fraction=piece.ShineAnimFrame-frame,previous=1f-fraction,factor=(float)piece.ShineFactor;
            int first=ShineDirections[frame],second=ShineDirections[unchecked(frame+1)%10];
            piece.Float(0x34+first*4,piece.Float(0x34+first*4)+previous*factor);
            piece.Float(0x34+second*4,piece.Float(0x34+second*4)+fraction*factor);
            AddNeighbor(first,previous);AddNeighbor(second,fraction);
            void AddNeighbor(int direction,float weight)
            {
                if(direction==9)return;
                NativePoint delta=ShineNeighbors[direction];
                int col=unchecked(piece.Col+delta.X),row=unchecked(piece.Row+delta.Y);
                if(unchecked((uint)col)>=8 || unchecked((uint)row)>=8 || Grid[row*8+col] is not {} neighbor)return;
                int offset=0x34+((direction+4)%8)*4;
                float light=(float)((double)weight*piece.ShineFactor)*.3f;
                neighbor.Float(offset,neighbor.Float(offset)+light);
            }
        }
    }
}
