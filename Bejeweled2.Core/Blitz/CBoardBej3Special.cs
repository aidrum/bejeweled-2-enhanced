namespace Sexy;

public sealed record BlitzMultiFontGem(int FontKey,CPieceBej3State Piece);

public sealed partial class CBoardBej3State
{
    // Native MoveData vector+0xd0c, records0xb8 bytes. Only the stat used by
    // this routine is named; the remaining record is retained as raw storage.
    public List<CEffectState> MoveData {get;}=[];
    public List<CPieceBej3State> GemBatch {get;}=[]; // +0x1414
    public List<BlitzMultiFontGem> MultiFontGemBatch {get;}=[]; // +0x1420

    // WantSpecialPiece0x8a8f8; the caller's piece vector is not read. Blitz
    // flags come from the native static global, supplied by its future owner.
    public bool WantSpecialPiece(uint blitzFlags)
    {
        Byte(0x1149,0);
        // The first native scan calls the pure flag test and discards its
        // result. Retain the scan rather than importing Live's unused local.
        foreach(var piece in Grid)if(piece!=null)_=piece.IsFlagSet(6);
        if(Byte(0x1148)==0||Int(0x1134)==0||Byte(0x11d4)!=0)return false;
        uint max=0;bool first=true;
        foreach(var move in MoveData)
        {
            uint low=unchecked((uint)move.Int(0x40)),high=unchecked((uint)move.Int(0x44));
            // Native narrows the accumulator to32 bits on every iteration,
            // then sign-extends that word for the next unsigned64 comparison.
            uint sign=unchecked((uint)(unchecked((int)max)>>31));
            if(first||sign<high||(high==sign&&max<low))max=low;
            first=false;
        }
        int count=Int(0xd94);
        foreach(var piece in Grid)if(piece!=null&&piece.IsFlagSet(6))count=unchecked(count+1);
        bool drop=(blitzFlags&1)!=0||count==1
            ?Int(0x1138)==0&&unchecked((int)max)>=12
            :Int(0x1134)<=unchecked((int)max);
        if(drop)Byte(0x1149,1);
        if(Byte(0x1149)==0)return false;
        if(count>=8)Byte(0x1149,0);
        return Byte(0x1149)!=0;
    }

    // DropSpecialPiece0x994f8. The native unused vector copy is ownership
    // only. Preserve up to seven random color attempts and first-only batch
    // removal. Sample parameter is a native resource-global address.
    public void DropSpecialPiece(IReadOnlyList<CPieceBej3State> pieces,MTRand random,Action<uint> playSample)
    {
        if(Level>=7)return;
        if(Int(0x1c0)<1)playSample(0x2f63d0); // SOUND_MULTIPLIER_MAKE
        var selected=pieces[(int)(random.Next()%(uint)pieces.Count)];
        for(int attempt=0;attempt<7;attempt++)
        {
            selected.Color=(int)(random.Next()%7);int count=0;
            foreach(var piece in Grid)if(piece!=null&&piece.Y>0f&&piece.Color==selected.Color)count++;
            if(count>=4)break;
        }
        RemoveGemFromBatch(selected);
        int index=MultiFontGemBatch.FindIndex(g=>g.Piece==selected);if(index>=0)MultiFontGemBatch.RemoveAt(index);
        selected.SetFlag(6);Level=unchecked(Level+1);Int(0x1138,Int(0xdac));Byte(0x1148,0);Int(0x1134,0);
    }

    // RemoveGemsFromBlitzBatch0x8a2e8: erase only the first match.
    public void RemoveGemFromBatch(CPieceBej3State piece)
    {int index=GemBatch.IndexOf(piece);if(index>=0)GemBatch.RemoveAt(index);}

    // PiecesDropped0x8f2e4. Original offline boost placement and red-coin
    // conversion; no later Live boost/mode rules. FindMove's extra native
    // stack argument is unused, so candidate filtering preserves that fact.
    public bool PiecesDropped(IReadOnlyList<CPieceBej3State> pieces,MTRand random,Action<uint> playSample)
    {
        if(Byte(0x1580)!=0)
        {
            if(Rare is {} initialRare)
            {
                // 1.5.5 moves the corner boosts and rare activation ahead
                // of Free Multiplier/Mystery. Preserve that RNG order only
                // in the explicitly selected later-version extension.
                if(PendingBoost(2))PlaceBottomBoost(0,17,2);
                if(PendingBoost(4))PlaceBottomBoost(7,18,4);
                initialRare.Apply(this,random,playSample);
            }
            int multiplierColor=-2;
            if(PendingBoost(0x10)&&Level<7)
            {
                CPieceBej3State selected=null!;
                for(int attempt=0;attempt<100;attempt++)
                {
                    int row=(int)(random.Next()&3),col=(int)(random.Next()&7);selected=Grid[row*8+col]!;
                    if(!FindMove(null,0,true,true)){multiplierColor=selected.Color;break;}
                }
                selected.ClearFlags();selected.SetFlag(6);Level=unchecked(Level+1);ApplyBoost(0x10);
            }
            if(PendingBoost(1))
            {
                CPieceBej3State selected;int attempt=0;
                do
                {
                    int row,col;
                    do
                    {
                        do{row=(int)(random.Next()&7);col=(int)(random.Next()&7);}while(row==7&&(col==0||col==7));
                        selected=Grid[row*8+col]!;
                    }while(selected.Flags!=0);
                    bool adjacent=false;
                    ReadOnlySpan<int> dr=[1,-1,0,0],dc=[0,0,1,-1];
                    for(int i=0;i<4;i++)
                    {
                        int r=unchecked(selected.Row+dr[i]),c=unchecked(selected.Col+dc[i]);
                        if(r>=0&&r<8&&c>=0&&c<8&&Grid[r*8+c] is {} neighbor&&neighbor.Color==multiplierColor)adjacent=true;
                    }
                    if(!adjacent)break;
                    attempt++;
                }while(attempt<100);
                selected.SetFlag(19);ApplyBoost(1);
            }
            if(PendingBoost(2))PlaceBottomBoost(0,17,2);
            if(PendingBoost(4))PlaceBottomBoost(7,18,4);
            Byte(0x1580,0);
        }
        if(Rare is {} rare&&!rare.Drops.PiecesDropped(this,pieces,rare.Rand))return false;
        if(Byte(0x11d4)==0)
        {
            foreach(var piece in pieces)
            {
                if(piece.Color!=0||unchecked(Int(0xdac)-Int(0x1584))<1000)continue;
                if((random.Next()&1)!=0)continue;
                if(Rare is not null&&piece.Flags!=0)continue;
                Int(0x1584,Int(0xdac));playSample(0x2f6368); // SOUND_COIN_CREATED
                piece.ClearFlags();piece.SetFlag(16);piece.Counter=3;
            }
        }
        return true;

        bool PendingBoost(int bit)=>(Int(0x1150)&bit)==0&&(Int(0x114c)&bit)!=0;
        void ApplyBoost(int bit){if(PendingBoost(bit))Int(0x1150,Int(0x1150)|bit);}
        void PlaceBottomBoost(int col,int flag,int mask)
        {
            var piece=Grid[56+col]!;while(piece.Flags!=0)piece=Grid[56+(int)(random.Next()&7)]!;
            piece.Color=-1;piece.SetFlag(flag);piece.CanDestroy=false;ApplyBoost(mask);
        }
    }
}
