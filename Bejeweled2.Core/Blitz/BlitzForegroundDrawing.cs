namespace Sexy;

public sealed record BlitzForegroundDrawCalls(BlitzGemDrawCalls Gems,Action<bool> FastStretch,
    Action<float,byte> Progress,Action<uint,float,float,NativeSourceRect> RegionF,Action<CEffectState> Storm)
{public Action? RareEffects {get;init;}}

public sealed partial class CBoardBej3State
{
    // Complete piece traversal0x8d008. The native storm-color mask starts at
    // all ones and ORs bits; it does not suppress storm-colored gems like Live.
    public void DrawPiecesNative(NativePoint appSize,BlitzGemDrawCalls calls)
    {
        var c=calls.Graphics;MultiFontGemBatch.Clear();
        for(int row=0;row<8;row++)for(int col=0;col<8;col++)
        {
            if(Grid[row*8+col] is not {} piece)continue;bool swapping=false;
            foreach(var swap in Swaps)if(!swap.IgnoreForFalling&&(ReferenceEquals(swap.First,piece)||ReferenceEquals(swap.Second,piece))){swapping=true;break;}
            if(!swapping&&GlobalMembersPieceBej3.GetFlagBit(unchecked(piece.Color+2))!=0)DrawPieceNative(piece,calls);
        }
        for(int i=0;i<Swaps.Count;i++)
        {
            var swap=Swaps[i];float scale=(float)swap.SecondCurve.GetOutVal();
            if(swap.Second is {} second&&swap.FirstCurve.GetOutVal()<=Math.PI)DrawPieceNative(second,calls,1f-scale);
            DrawPieceNative(swap.First??throw new InvalidOperationException("Native drawing requires swap piece1."),calls,scale+1f);
            if(swap.Second is {} after&&swap.FirstCurve.GetOutVal()>Math.PI)DrawPieceNative(after,calls,1f-scale);
        }
        float opacity=Float(0x1b4)*Float(0x1b8);
        for(int i=0;i<GemBatch.Count;i++)if(GemBatch[i].IsFlagSet(3)&&calls.VisiblePiece?.Invoke(GemBatch[i])!=false)DrawStarGemNative(GemBatch[i],opacity,calls);
        for(int i=0;i<MultiFontGemBatch.Count;i++)DrawMultiplierGemNative(MultiFontGemBatch[i],opacity,c);
        c.Colorize(true);double hide=CurveAt(0x1390).GetOutVal();
        c.Color(new(255,255,255,SignedFloatWord((float)((double)opacity*(1d-hide))*255f)));
        bool landscape=appSize.X>appSize.Y;int half=Int(0x100)/2-Int(0x100),width=c.ImageSize(0x2f6240).X;
        if(Int(0x1144)==-1||Int(0xd94)<2)
        {
            var size=c.ImageSize(0x2f6240);
            c.Region(c.ImageById(0x2749),landscape?unchecked(half-2-width/2):279,landscape?39:-46,new(0,0,size.X,size.Y));
        }
        else
        {
            uint image=c.ImageById(unchecked(0x2742+Int(0x1144))),text=c.ImageById(unchecked(0x2748+Int(0xd94)));
            var imageSize=c.ImageSize(image);
            c.Region(image,landscape?unchecked(half-4-width/2):277,landscape?38:-47,new(0,0,imageSize.X,imageSize.Y));
            var textSize=c.ImageSize(text);
            c.Region(text,landscape?unchecked(half+6-width/2):287,landscape?48:-37,new(0,0,textSize.X,textSize.Y));
        }
        c.Colorize(false);
    }

    // Complete additive overlay0x89848: blazing fill, timer warning, nine
    // facet draws, glint vector retirement, then original flame overlays.
    public void DrawAdditiveNative(NativePoint appSize,BlitzGemDrawCalls calls)
    {
        var c=calls.Graphics;c.DrawMode(1);float blazing=Float(0xfb0);
        if(blazing>0f)
        {
            float angle=(float)((double)Tick*.070312502793967723846435546875d);float sin=NativeBoardTrig.Sin(DrawTrigIndex(angle));
            float level=blazing*4f;int alpha=level>1f?100:SignedFloatWord(level*100f);
            c.Color(new(255,SignedFloatWord(sin*32f+128f),SignedFloatWord(sin*16f+64f),alpha));var grid=c.ImageSize(0x2f6188);
            c.Fill(new(Int(0x100),Int(0x104),grid.X,grid.Y));c.Color(c.White);
        }
        if(Byte(0x1b0)!=0)
        {
            c.Colorize(true);c.Color(new(255,128,128));var grid=c.ImageSize(0x2f6188);
            if(appSize.X>appSize.Y)
            {
                var chip=c.ImageSize(0x2f62d8);
                c.Stretch(0x2f62d8,unchecked(Int(0x100)+3-chip.X),Int(0x104),chip.X,grid.Y);
                c.Stretch(0x2f62d8,unchecked(Int(0x100)+grid.X+12-chip.X),Int(0x104),chip.X,grid.Y);
            }
            else
            {
                var chip=c.ImageSize(0x2f62dc);
                c.Stretch(0x2f62dc,Int(0x100),unchecked(Int(0x104)-12),grid.X,chip.Y);
                c.Stretch(0x2f62dc,Int(0x100),unchecked(Int(0x104)+grid.Y-3),grid.X,chip.Y);
            }
        }
        c.Push();c.Translate(Int(0x100),Int(0x104));c.Colorize(true);float opacity=Float(0x1b4)*Float(0x1b8);
        for(int i=0;i<GlintingPieces.Count;i++)
        {
            var piece=GlintingPieces[i];
            if(calls.VisiblePiece?.Invoke(piece)==false)continue;
            for(int facet=0;facet<9;facet++)
            {
                float value=piece.Float(0x28+facet*4);if(!((double)value>.01d))continue;
                float intensity=(opacity*value)*255f;int shade=SignedFloatWord(intensity>255f?255f:intensity);
                c.Color(new(shade,shade,shade));c.Region(0x2f62c4,
                    unchecked(SignedFloatWord(piece.X)+piece.Int(0x18)),unchecked(SignedFloatWord(piece.Y)+piece.Int(0x1c)),new(facet*40,unchecked(piece.Color*40),40,40));
            }
        }
        GlintingPieces.Clear();
        for(int i=0;i<GemBatch.Count;i++)if(GemBatch[i].IsFlagSet(1)&&calls.VisiblePiece?.Invoke(GemBatch[i])!=false)DrawFlameOverlayNative(GemBatch[i],opacity,calls);
        c.Pop();
    }

    // Complete original foreground0x8d5a0. Shared progress geometry/drawing
    // and storm drawing are explicit original callees supplied by the owner.
    public void DrawForegroundNative(NativePoint appSize,BlitzHudProcessState process,BlitzForegroundDrawCalls calls)
    {
        if(Int(0xb8)==3)return;var c=calls.Gems.Graphics;process.DrawingMarker=0;
        c.Colorize(true);c.Image(0x2f6188,Int(0x100),Int(0x104));calls.FastStretch(true);
        if(Int(0xa8)==0)calls.Progress(Float(0xe0),Byte(0x1b0));DrawFrameNative(appSize,c);
        c.Push();c.Translate(Int(0x100),Int(0x104));DrawPiecesNative(appSize,calls.Gems);
        if(SelectedPiece is {} selected)
        {
            c.Color(c.White);calls.RegionF(0x2f623c,(float)SignedFloatWord(selected.X),(float)SignedFloatWord(selected.Y),new(0,0,39,39));
        }
        if(HintPiece is {} hint&&Byte(0x11d4)==0)
        {
            float opacity=Float(0x1b4)*Float(0x1b8),alpha=opacity*255f;
            int x=SignedFloatWord(hint.X+0f),y=SignedFloatWord(hint.Y+0f);
            c.Colorize(true);c.DrawMode(1);float fade=(float)hint.Int(0x5c)*.1f;if(!(fade<1f))fade=1f;
            c.Color(new(255,255,255,SignedFloatWord((opacity*fade)*255f)));
            int life=hint.Int(0x5c),frame=hint.Int(0x60);
            if(life>79)c.Cel(0x2f62d0,SignedDoubleWord((double)x+6.09375d),SignedDoubleWord((double)y-3.28125d),frame%14);
            life=hint.Int(0x5c);frame=hint.Int(0x60);
            if(frame>7&&life>39)c.Cel(0x2f62d0,SignedDoubleWord((double)x-1.40625d),SignedDoubleWord((double)y+1.40625d),unchecked(frame-8)%14);
            frame=hint.Int(0x60);life=hint.Int(0x5c);
            if(frame>=16&&life>=0)c.Cel(0x2f62d0,SignedDoubleWord((double)x+2.34375d),SignedDoubleWord((double)y+8.90625d),unchecked(frame-16)%14);
            Arrow(x,y);
            if(hint.Int(0x64)!=0||hint.Int(0x68)!=0)
            {
                x=SignedFloatWord((float)unchecked(hint.Int(0x64)*40)+hint.X);y=SignedFloatWord((float)unchecked(hint.Int(0x68)*40)+hint.Y);
                c.Colorize(true);Arrow(x,y);
            }
            void Arrow(int px,int py)
            {
                int remaining=hint.Int(0x5c);if(remaining<=89)return;c.DrawMode(0);
                double time=(double)unchecked(200-unchecked(remaining-90))*.125d;
                float wave=(1f-NativeBoardTrig.Cos(DrawTrigIndex((float)time)))*.5f;
                int bob=unchecked(SignedFloatWord(wave*5f)-23+py);
                c.Color(new(255,255,255,SignedFloatWord(alpha)));c.Image(0x2f6228,unchecked(px-3),bob);c.DrawMode(1);
                c.Color(new(255,255,255,SignedFloatWord((wave*255f)*opacity)));c.Image(0x2f6008,unchecked(px+11),unchecked(bob+10));
            }
        }
        if(Byte(0x1078)==0)for(int i=0;i<LightningStorms.Count;i++)calls.Storm(LightningStorms[i]);
        calls.RareEffects?.Invoke();
        c.Pop();DrawAdditiveNative(appSize,calls.Gems);
    }
    private static int DrawTrigIndex(float angle)=>Math.Abs(SignedDoubleWord((double)(angle*4096f)/6.28318d)%4096);
}
