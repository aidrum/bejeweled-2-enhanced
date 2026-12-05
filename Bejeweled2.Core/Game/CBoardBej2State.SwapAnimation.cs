namespace Sexy;

public sealed record OriginalDialogRequest(int Id,string Body,int ButtonId,string ButtonText,string Heading="",int ButtonColor=1);

public sealed partial class CBoardBej2State
{
    public bool Field3459;                // +0x3459, a swap has reached the board.
    public bool DoubleUpdateMode;         // +0xac, original legacy mode 5.
    public bool AllowUnmatchedSwap;       // +0xcc5
    public bool FieldCCC;                 // +0xccc
    public uint TutorialFlags;            // Player profile +4, not a board offset.
    public Action<int>? RecordTutorialSeen; // Host binding for the profile shadow.
    public int ActiveDialogId;            // Managed identity of native +0x3348 widget.
    public List<OriginalDialogRequest> DialogRequests {get;}=[];
    public List<float[]> LightningBolts {get;}=[]; // Native +0x34b8, each object 0x8c bytes.
    public float SwapScale => BitConverter.Int32BitsToSingle(SwapStep); // +0xe94 is float storage.

    // ARMv7 0x000782fc. resolveMatches is the native 0x0006f19c dependency;
    // separating this call allows instruction-derived animation fixtures without
    // replacing the scanner or its explosion effects in the runtime.
    public void UpdateSwapAnimation(Func<bool> resolveMatches,Action<OriginalDialogRequest>? present=null)
    {
        DirtyRequests=unchecked(DirtyRequests+1);
        Field3459=true;
        SwapAngle=unchecked(SwapAngle+(HyperSwap?4:5));
        if(GameState==2)SwapStep=BitConverter.SingleToInt32Bits(Math.Max(SwapAngle/-180f+1f,0f));
        if(HyperSwap && SwapAngle>89 && LightningBolts.Count==0)
        {
            CPieceBej2 source=SwapPieceA!;
            int x=(int)(source.X+20f),y=(int)(source.Y+20f);
            CreateLightning(x,y,x,y);
        }
        if(SwapAngle!=180)
        {
            double cosine=Math.Cos((SwapAngle*3.14159)/180.0);
            UpdatePosition(SwapPieceA!,cosine);
            if(SwapPieceB is {} b)UpdatePosition(b,cosine);
            return;
        }

        CPieceBej2 a=SwapPieceA!;
        CPieceBej2? other=SwapPieceB;
        Grid[a.Row*8+a.Col]=null;
        if(other is not null)Grid[other.Row*8+other.Col]=null;
        CompleteMove(a);
        if(other is not null)CompleteMove(other);
        if(FieldEC>=101 || !DoubleUpdateMode){ComboSoundIndex=0;CascadeLines=0;}
        if(HyperSwap)
        {
            GameState=13;SwapPieceA=null;SwapPieceB=null;FieldCCC=true;return;
        }
        if(resolveMatches())
        {
            AdvanceMoveTree();GameState=5;SwapPieceA=null;SwapPieceB=null;
            if(FieldE70){FieldE70=false;StoppedSounds.Add(0x1b);}
            FieldCCC=false;return;
        }
        if(GameState!=3 || AllowUnmatchedSwap || DisableMatches)
        {
            SwapPieceA=null;SwapPieceB=null;GameState=1;return;
        }
        Reverse(a);
        if(other is not null)Reverse(other);
        SwapAngle=0;
        if(TutorialNeeded(0))
        {
            ActiveDialogId=0x1b;
            var request=new OriginalDialogRequest(0x1b,"Each swap must create a row of three or more identical gems.",0x3ea,"OK");
            DialogRequests.Add(request);present?.Invoke(request);
            if(LevelNumber>0)MarkTutorialSeen(0);
        }
        SoundEvents.Add(new("SOUND_BAD",0));
        int bucket=DisableMatches?0:1;
        if(BoardHistory[bucket].Count>0)
        {
            if(BoardHistoryPosition[bucket]>=0)BoardHistoryPosition[bucket]--;
            BoardHistory[bucket].RemoveAt(0);
        }
        GameState=4;
    }

    private void UpdatePosition(CPieceBej2 piece,double cosine)
    {
        piece.X=(int)(SwapCenterX+piece.Int(0x7c)*cosine);
        piece.Y=(int)(SwapCenterY+piece.Int(0x80)*cosine);
    }
    private void CompleteMove(CPieceBej2 piece)
    {
        piece.Col=unchecked(piece.Col+piece.Int(0x84));piece.Row=unchecked(piece.Row+piece.Int(0x88));
        piece.X=unchecked(piece.Col*40);piece.Y=PieceTargetY(piece.Row);
        Grid[piece.Row*8+piece.Col]=piece;
    }
    private static void Reverse(CPieceBej2 piece)
    {
        foreach(int offset in new[]{0x7c,0x80,0x84,0x88})piece.Int(offset,unchecked(-piece.Int(offset)));
    }

    // ARMv7 0x00032910 / 0x00032928, including register-shift semantics:
    // ARM shifts of 32 or more produce zero instead of C#'s masked count.
    public bool TutorialNeeded(int index)
    {
        int shift=index&255;uint mask=shift>=32?0:1u<<shift;
        return (TutorialFlags&mask)==0;
    }
    public void MarkTutorialSeen(int index)
    {
        int shift=index&255;if(shift<32)TutorialFlags|=1u<<shift;
        RecordTutorialSeen?.Invoke(index);
    }

    // ARMv7 0x00063d08: eight duplicated control points and perpendicular
    // displacement. Constants below retain the target's rounded float values.
    public void CreateLightning(int x1,int y1,int x2,int y2)
    {
        float dx=unchecked(x2-x1),dy=unchecked(y2-y1);
        float angle=(float)Math.Atan2(dy,dx)-BitConverter.Int32BitsToSingle(0x3fc90fd0);
        float distance=MathF.Sqrt(dx*dx+dy*dy);
        var bolt=new float[35];
        bolt[33]=(float)(Math.Cos(angle)*distance*0.4000000059604645);
        bolt[34]=(float)(distance*Math.Sin(angle)*0.4000000059604645);
        float[] from=[1f,0.8571428656578064f,0.7142857313156128f,0.5714285373687744f,
            0.4285714030265808f,0.2857142686843872f,0.1428571343421936f,0f];
        float[] to=[0f,0.1428571492433548f,0.2857142984867096f,0.4285714328289032f,
            0.5714285969734192f,0.7142857313156128f,0.8571428656578064f,1f];
        for(int i=0;i<8;i++)
        {
            float x=((float)x1*from[i]+(float)x2*to[i])+SpawnOffset100;
            float y=((float)y1*from[i]+(float)y2*to[i])+SpawnOffset104;
            // The native first/last endpoints omit multiplication by one.
            bolt[i*4]=x;bolt[i*4+1]=y;bolt[i*4+2]=x;bolt[i*4+3]=y;
        }
        LightningBolts.Add(bolt);
    }
}
