namespace Sexy;

public sealed partial class CBoardBej3State
{
    private void RemoveFontBatchPiece(CPieceBej3State piece)
    {int index=MultiFontGemBatch.FindIndex(g=>g.Piece==piece);if(index>=0)MultiFontGemBatch.RemoveAt(index);}

    // Flameify0x8aebc: unlike hypergem creation, color -1 is an immediate exit.
    // Other flags are retained except the four explicit original exclusions.
    public void Flameify(CPieceBej3State piece,Action<uint> playSample)
    {
        if(piece.Color==-1)return;
        RemoveGemFromBatch(piece);RemoveFontBatchPiece(piece);
        if(Int(0x1c0)<1)playSample(0x2f63d8); // SOUND_MULTISHOT
        piece.ClearFlag(13);piece.ClearFlag(7);piece.ClearFlag(8);piece.ClearFlag(11);piece.SetFlag(1);
        piece.Int(0x16c,25);piece.Matching=false;piece.Int(0x24,0);GemBatch.Add(piece);
    }

    // Hypergemify0x8abf8. Preserve original color in+0x1fc and board tick in
    //+0x1f0; all flags are cleared before flag2 is installed.
    public void Hypergemify(CPieceBej3State piece,Action<uint> playSample)
    {
        RemoveGemFromBatch(piece);RemoveFontBatchPiece(piece);
        if(Int(0x1c0)<1)playSample(0x2f63b4); // SOUND_HYPERGEM_CREATE
        piece.ClearFlags();piece.SetFlag(2);piece.Int(0x1f0,Tick);piece.Int(0x1fc,piece.Color);piece.Color=-1;
        piece.Int(0x16c,25);piece.Matching=false;piece.ClearFlag(1);
    }

    // iOS star-gem creation0x8ad08. Live calls flag3 LASER; the target draws
    // IMAGE_STAR_GEM/STAR_FRONT and uses the original lightning-create sound.
    public void StarGemify(CPieceBej3State piece,Action<uint> playSample)
    {
        if(piece.Color==-1)return;
        RemoveGemFromBatch(piece);RemoveFontBatchPiece(piece);
        if(Int(0x1c0)<1)playSample(0x2f63c4); // SOUND_LIGHTNING_MAKE
        piece.ClearFlag(13);piece.ClearFlag(7);piece.ClearFlag(8);piece.ClearFlag(11);piece.SetFlag(3);
        piece.Int(0x16c,25);piece.Matching=false;GemBatch.Add(piece);
        Int(0x1570,unchecked(Int(0x1570)+1));if(Int(0x1570)>3)Int(0x1564,10);
    }

    //0x8b058: original row-unrolled OR chain transforms the first flagged
    // piece of each row only. It does not process every flagged piece at once.
    public void ResolveInfernoSwaps(MTRand random,Action<uint> playSample)
    {
        for(int row=0;row<8;row++)
        {
            CPieceBej3State? selected=null;
            for(int col=0;col<8;col++)if(Grid[row*8+col] is {} piece&&piece.IsFlagSet(19)){selected=piece;break;}
            if(selected is null)continue;
            selected.ClearFlag(19);
            switch(random.Next()%3)
            {case 0:Flameify(selected,playSample);break;case 1:Hypergemify(selected,playSample);break;case 2:StarGemify(selected,playSample);break;}
        }
    }
}
