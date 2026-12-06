namespace Sexy;

public sealed record BlitzGemDrawCalls(BlitzBoardDrawCalls Graphics,Func<uint,int> FrameCount,
    Func<uint,NativePoint> CelSize,Action<uint,float,float> ImageF,
    Action<uint,int,int,double> Rotated)
{
    public Action<CPieceBej3State,float>? PhoenixPiece {get;init;}
    public Func<CPieceBej3State,bool>? VisiblePiece {get;init;}
    public Action<CPieceBej3State,double>? StarGemArtwork {get;init;}
}

public sealed partial class CBoardBej3State
{
    public List<CPieceBej3State> GlintingPieces {get;}=[]; // vector+0x1434.
    public CPieceBej3State? HintPiece {get;set;} // native pointer+0x1430.
    private static readonly int[] BlitzShineDirections=[0,4,8,2,6,3,7,8,1,5]; //0x2ac4e0.
    private static readonly NativePoint[] BlitzShineNeighbors=
        [new(0,-1),new(-1,-1),new(-1,0),new(-1,1),new(0,1),new(1,1),new(1,0),new(1,-1),new(0,0)]; // All nine pairs at0x2ac498; direction8 is the center.

    // Complete DrawPiece0x8b1f4. Its caller supplies a scale in r3, but this
    // target never reads it. Do not import Live's SetScale or shrinking rules.
    public void DrawPieceNative(CPieceBej3State piece,BlitzGemDrawCalls calls,float unusedScale=1f)
    {
        if(piece.IsFlagSet(3)||calls.VisiblePiece?.Invoke(piece)==false)return;var c=calls.Graphics;
        float opacity=Float(0x1b4)*Float(0x1b8);
        if(Rare is not null&&piece.IsFlagSet(11)){calls.PhoenixPiece!(piece,opacity);return;}
        if(Byte(0x108c)!=0&&piece.MoveCreditId!=-1){c.Color(c.White);c.Font(0x2f6328);}
        c.Colorize(true);double alpha=piece.CurveAt(0x80).GetOutVal();
        c.Color(new(255,255,255,SignedDoubleWord(alpha*255d*(double)(1f-Float(0x107c))*(double)opacity)));
        if(piece.IsFlagSet(2))DrawHypergemNative(piece,opacity,c);
        else if(piece.IsFlagSet(6)&&!piece.Matching)MultiFontGemBatch.Add(new(Int(0xd94),piece));
        else if(piece.IsFlagSet(18)||piece.IsFlagSet(17))
        {
            var button=calls.CelSize(0x2f622c);
            c.Image(c.ImageById(0x27b2),SignedFloatWord(piece.CX()-(float)(button.X/2)),SignedFloatWord(piece.CY()-(float)(button.Y/2)));
            // Both native +0x8b5e8/+0x8bc08 refer to IMAGE_SCRAMBLE;
            // retain those dimensions for the detonator too.
            var size=calls.CelSize(0x2f6238);uint image=c.ImageById(piece.IsFlagSet(18)?0x27b1:0x27b0);
            c.Image(image,SignedFloatWord(piece.CX()-(float)(size.X/2)),SignedFloatWord(piece.CY()-(float)(size.Y/2)));
        }
        else
        {
            uint image=c.ImageById(unchecked(0x272a+piece.Color));int count=calls.FrameCount(image);
            int frame=SignedFloatWord((float)count*piece.Float(0x158));_ = unchecked(frame+1)%count;
            if(piece.Matching)c.Cel(c.ImageById(unchecked(0x2731+piece.Color)),SignedFloatWord(piece.X),SignedFloatWord(piece.Y),piece.Int(0x24));
            else if(ReferenceEquals(piece,SelectedPiece))
                c.Cel(image,SignedFloatWord((float)piece.Int(0x18)+piece.X),SignedFloatWord((float)piece.Int(0x1c)+piece.Y),piece.Int(0x238));
            else
            {
                int x=unchecked(SignedFloatWord(piece.X)+piece.Int(0x18)),y=unchecked(SignedFloatWord(piece.Y)+piece.Int(0x1c));
                c.Cel(image,SignedFloatWord((float)x+piece.Float(0x544)),SignedFloatWord((float)y+piece.Float(0x548)),0);
                if(piece.Int(0x238)==0){PrepareGemLightingNative(piece);GlintingPieces.Add(piece);}
            }
            if(piece.IsFlagSet(16))c.Region(c.ImageById(0x27b5),unchecked(SignedFloatWord(piece.X)+12),unchecked(SignedFloatWord(piece.Y)+12),new(0,0,17,17));
            c.Colorize(false);
        }
        if(piece.Int(0x5c)>0)HintPiece=piece;else if(ReferenceEquals(HintPiece,piece))HintPiece=null;
        if(piece.CurveAt(0x248).GetOutVal()!=0d)
        {
            c.Colorize(true);double hint=piece.CurveAt(0x248).GetOutVal();
            c.Color(new(255,255,255,SignedDoubleWord((double)opacity*hint*255d)));
            float x=piece.CX(),y=piece.CY();double offset=piece.CurveAt(0x2b4).GetOutVal();
            calls.ImageF(0x2f6008,x,(float)((double)y+offset));c.Colorize(false);
        }
    }

    // Inlined lighting in0x8b1f4. It clears the current gem immediately,
    // unlike the ordinary board's separate all-pieces preparation loops.
    private void PrepareGemLightingNative(CPieceBej3State piece)
    {
        for(int i=0;i<9;i++)piece.Float(0x28+i*4,0);
        if(Byte(0x1c8)!=0)
        {
            float position=(float)unchecked(piece.Row+piece.Col)*.0625f;
            float gain=1f+Math.Abs(Float(0x1cc)-position)*-9f;
            if(gain>0f)
            {piece.Float(0x34,piece.Float(0x34)+gain*.8f);float light=gain*.6f;piece.Float(0x44,piece.Float(0x44)+light);piece.Float(0x48,piece.Float(0x48)+light);}
        }
        int frame=SignedFloatWord(piece.Float(0x58));float fraction=piece.Float(0x58)-(float)frame,previous=1f-fraction;
        int first=BlitzShineDirections[frame],second=BlitzShineDirections[unchecked(frame+1)%10];
        float factor=(float)piece.Double(0x50);
        piece.Float(0x28+first*4,piece.Float(0x28+first*4)+previous*factor);
        piece.Float(0x28+second*4,piece.Float(0x28+second*4)+factor*fraction);
        Neighbor(first,previous);Neighbor(second,fraction);
        void Neighbor(int direction,float weight)
        {
            if(direction==9)return;var offset=BlitzShineNeighbors[direction];
            int col=unchecked(piece.Col+offset.X),row=unchecked(piece.Row+offset.Y);
            if(unchecked((uint)col)>7||row<0||row>7||Grid[row*8+col] is not {} neighbor)return;
            float light=(float)((double)weight*piece.Double(0x50))*.3f;int at=0x28+((direction+4)%8)*4;
            neighbor.Float(at,neighbor.Float(at)+light);
        }
    }

    // Complete hypergem base0xab360. Native animation counters advance in Draw.
    private void DrawHypergemNative(CPieceBej3State piece,double opacity,BlitzBoardDrawCalls c)
    {
        c.Colorize(true);c.Color(new(255,255,255,SignedDoubleWord(opacity*255d)));
        c.Cel(0x2f6194,unchecked(SignedFloatWord(piece.X)+piece.Int(0x18)),unchecked(SignedFloatWord(piece.Y)+piece.Int(0x1c)),piece.Int(0x56c));
        if(unchecked(Tick-piece.Int(0x578))>4){piece.Int(0x56c,piece.Int(0x56c)==19?0:unchecked(piece.Int(0x56c)+1));piece.Int(0x578,Tick);}
        c.Colorize(false);
    }

    // Complete star front0xab458. The initial flag3 test skips the ordinary
    // base entirely; this batch pass is the target's actual star drawing.
    private void DrawStarGemNative(CPieceBej3State piece,double opacity,BlitzGemDrawCalls calls)
    {
        var c=calls.Graphics;
        c.Colorize(true);c.Color(new(255,255,255,SignedDoubleWord(opacity*255d)));
        if(calls.StarGemArtwork is {} artwork)artwork(piece,opacity);
        else
        {
            c.Cel(c.ImageById(unchecked(0x2738+piece.Color)),unchecked(piece.Int(0x18)-5+SignedFloatWord(piece.X)),unchecked(piece.Int(0x1c)-5+SignedFloatWord(piece.Y)),piece.Int(0x570));
            c.Cel(0x2f618c,unchecked(piece.Int(0x18)-20+SignedFloatWord(piece.X)),unchecked(piece.Int(0x1c)-20+SignedFloatWord(piece.Y)),piece.Int(0x574));
        }
        if(unchecked(Tick-piece.Int(0x578))>9)
        {piece.Int(0x570,piece.Int(0x570)==9?0:unchecked(piece.Int(0x570)+1));piece.Int(0x574,piece.Int(0x574)==10?0:unchecked(piece.Int(0x574)+1));piece.Int(0x578,Tick);}
        c.Colorize(false);
    }

    // Complete multiplier batch drawing0xabdf4.
    private static void DrawMultiplierGemNative(BlitzMultiFontGem entry,double opacity,BlitzBoardDrawCalls c)
    {
        var piece=entry.Piece;c.Colorize(true);c.Color(new(255,255,255,SignedDoubleWord(opacity*255d)));
        c.Region(c.ImageById(unchecked(0x2742+piece.Color)),unchecked(SignedFloatWord(piece.X)-2),unchecked(SignedFloatWord(piece.Y)-2),new(0,0,44,44));
        c.Region(c.ImageById(unchecked(0x2749+entry.FontKey)),unchecked(SignedFloatWord(piece.X)+8),unchecked(SignedFloatWord(piece.Y)+8),new(0,0,25,25));c.Colorize(false);
    }

    // Complete flame overlay0xab5c0, including the target's original final
    // negative-angle check against the FIRST rotation, not the second.
    private static void DrawFlameOverlayNative(CPieceBej3State piece,double opacity,BlitzGemDrawCalls calls)
    {
        var c=calls.Graphics;c.Colorize(true);c.Color(new(255,255,255,SignedDoubleWord(opacity*255d)));
        int x=unchecked(SignedFloatWord(piece.X)-9),y=unchecked(SignedFloatWord(piece.Y)-9);
        double pulse=Math.Abs((piece.Double(0x564)+piece.Double(0x564))-1d);
        c.Color(new(255,255,255,SignedDoubleWord(opacity*255d*pulse)));calls.Rotated(0x2f62d4,x,y,piece.Double(0x554));
        c.Color(new(255,255,255,SignedDoubleWord(opacity*255d*(1d-Math.Abs((piece.Double(0x564)+piece.Double(0x564))-1d)))));calls.Rotated(0x2f62d4,x,y,piece.Double(0x55c));
        c.Colorize(false);double angle=piece.Double(0x554)+.015d;piece.Double(0x554,angle);
        if(angle>6.28318d){angle-=6.28318d;piece.Double(0x554,angle);}
        double blend=piece.Double(0x564)+.006d;piece.Double(0x564,blend);if(blend>1d)piece.Double(0x564,blend-1d);
        piece.Double(0x55c,piece.Double(0x55c)-.004d);if(angle<0d)piece.Double(0x554,angle+6.28318d);
    }
}
