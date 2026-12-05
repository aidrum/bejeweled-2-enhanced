namespace Sexy;

// iOS1.5.5 PiecesDropped0x75100: the rare-specific sections are kept
// separate from the1.5.2 boost/refill payload and its original flag layout.
public sealed class NativeBlitzRareDrops
{
    public bool PhoenixEnabled,PhoenixExploding,PhoenixPresent,PhoenixCreated;
    public int SpawnCount,PrismDelay;
    public Dictionary<int,NativePhoenixPiece> PhoenixPieces {get;}=[];

    //0x751c0..0x75288: three distinct, currently unflagged cells. Each probe
    // consumes row THEN column from the board-local MT, including retries.
    public static void PlaceMoonstone(CBoardBej3State board,MTRand random,Action<uint> playSample)
    {
        for(int i=0;i<3;i++)
        {
            CPieceBej3State? piece;
            do{int row=(int)(random.Next()&7),col=(int)(random.Next()&7);piece=board.Grid[row*8+col];}while(piece is null||piece.Flags!=0);
            //1.5.5 Laserify0x74cb4 maps to the already ported1.5.2
            // StarGemify operation; flag indices differ between executables.
            board.StarGemify(piece,playSample);
        }
    }

    //0x7576c..0x758b0. False requests the existing refill retry, which
    // recolors the complete newly-created batch in its original order.
    public bool PiecesDropped(CBoardBej3State board,IReadOnlyList<CPieceBej3State> pieces,Func<int> rand)
    {
        bool ending=board.Byte(0x11d4)!=0;
        if(!PhoenixEnabled||PhoenixExploding||PhoenixPresent||PrismDelay>0||SpawnCount>5&&(!ending||SpawnCount>=7))return true;
        bool accepted=true;
        for(int i=0;i<pieces.Count;i++)
        {
            int index=pieces.Count>4?(int)(unchecked((uint)rand())%(uint)pieces.Count):i;
            var piece=pieces[index];if(piece is null||piece.Flags!=0)continue;
            SpawnCount=unchecked(SpawnCount+1);PhoenixCreated=false;
            piece.ClearFlags();piece.SetFlag(11);piece.Int(0x1fc,piece.Color);piece.Color=-1;
            // The later piece appends its new color/crossfade fields. Avoid
            // extending/overwriting the pinned1.5.2 native byte payload.
            var animation=new NativePhoenixPiece{LastTick=board.Tick};
            PhoenixPieces[piece.Id]=animation;
            if(!HasSet(board,piece)||ending)return true;
            accepted=false;SpawnCount=unchecked(SpawnCount-1);piece.ClearFlags();piece.Color=piece.Int(0x1fc);piece.Int(0x1fc,-1);
            PhoenixPieces.Remove(piece.Id);
        }
        if(!accepted)PrismDelay=rand()%50;
        return accepted;
    }

    // Complete HasSet0x6f57c. Native null handling resets the color only,
    // and the preceding-prism bridge sets qualifying=true unconditionally.
    public static bool HasSet(CBoardBej3State board,CPieceBej3State? only)
    {
        for(int axis=0;axis<2;axis++)for(int line=0;line<8;line++)
        {
            int color=-1,count=0;bool previousPrism=false,qualifying=false;
            for(int position=0;position<8;position++)
            {
                var piece=board.Grid[axis==0?line*8+position:position*8+line];
                if(piece is null){color=-1;continue;}
                bool prism=piece.IsFlagSet(11);
                if((piece.Color==-1||piece.Color!=color)&&!prism)
                {
                    color=piece.Color;
                    if(!previousPrism||count>2){qualifying=ReferenceEquals(piece,only)||only is null;count=1;}
                    else {count=2;qualifying=true;}
                }
                else
                {
                    count=unchecked(count+1);qualifying|=ReferenceEquals(piece,only);
                    if(count>2&&qualifying)return true;
                }
                previousPrism=prism;
            }
        }
        return false;
    }
}
