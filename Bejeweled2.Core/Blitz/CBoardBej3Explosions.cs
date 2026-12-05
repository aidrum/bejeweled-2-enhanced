namespace Sexy;

public sealed record BlitzSmallExplosionCalls(MTRand GlobalRandom,Func<int,BlitzEffectData> AllocateEffect,
    Action<BlitzEffectData> AddEffect,Action<BlitzAddPointsRequest> AddPoints,
    Action<CPieceBej3State> MultiplierCollected,BlitzGameDeletePiece DeletePiece,Func<double,double,double> Atan2);

public sealed partial class CBoardBej3State
{
    // Complete BumpColumns0x8cca8. Atan2 is a platform libm dependency; the
    //4096-entry tables come from original Board constructor0x12a44.
    public void BumpColumns(int x,int y,float power,Func<double,double,double> atan2)
    {
        power*=.7f;
        for(int col=0;col<8;col++)
        {
            float first=0f,last=0f;
            for(int row=7;row>=-1;row--)
            {
                CPieceBej3State? piece=row<0?null:Grid[row*8+col];float dx,dy;bool active;
                if(piece is not null && piece.Y+20f<(float)y)
                {dx=(piece.X+20f)-(float)x;dy=(piece.Y+20f)-(float)y;active=true;}
                else if(row==-1){dx=(float)unchecked(20+col*40-x);dy=(float)unchecked(-20-y);active=false;}
                else continue;
                int index=0;
                if(dy!=0f||dx!=0f)
                {float angle=(float)atan2((double)dy,(double)dx);float scaled=angle*4096f;index=Math.Abs(SignedDoubleWord((double)scaled/6.28318d)%4096);}
                float xx=dx*dx,yy=dy*dy,distanceSquared=xx+yy;
                float distance=(float)(Math.Sqrt((double)distanceSquared)/40d),excess=distance-1f;
                float denominator=(excess>0f?excess:0f)+1f;
                float kick=power/denominator;kick*=NativeBoardTrig.Sin(index);kick*=-3.28125f;last=kick;
                if(!active)continue;
                if(first==0f)first=kick;
                piece!.FallVelocity=first<piece.FallVelocity?first:piece.FallVelocity;
                if(HasActiveMotionSwap(piece))for(int at=row;at<8;at++)
                {var p=Grid[at*8+col];if(p is not null)p.FallVelocity=p.FallVelocity>0f?p.FallVelocity:0f;}
            }
            Float(0x2e0+col*4,(last<first?last:first)*.3125f);
        }
    }

    // Complete SmallExplodeAt0x94d28. Both extra byte arguments are retained
    // for its callers but are unused by the target body. Presentation/scoring,
    // multiplier collection and deletion are explicit original dependencies.
    public void SmallExplodeAt(CPieceBej3State piece,float centerX,float centerY,byte process,byte fromFlame,
        MTRand global,BlitzCollectionCalls collection,Action<BlitzEffectData> addEffect,Func<double,double,double> atan2)=>
        SmallExplodeAt(piece,centerX,centerY,process,fromFlame,new BlitzSmallExplosionCalls(global,
            type=>BlitzEffectData.CreateNative(type,global),addEffect,collection.AddPoints,
            p=>MultiplierCollected(p,collection),(ref CPieceBej3State? p)=>DeletePiece(ref p,collection),atan2));

    public void SmallExplodeAt(CPieceBej3State piece,float centerX,float centerY,byte process,byte fromFlame,BlitzSmallExplosionCalls calls)
    {
        if(!piece.IsFlagSet(18)&&!piece.IsFlagSet(17))
            calls.AddPoints(new(SignedFloatWord(piece.X),SignedFloatWord(piece.Y),50,ExplosionColor(piece.Color),piece.Int(0x178),1,1,piece.MoveCreditId));
        CPieceBej3State? local=piece;
        if(piece.IsFlagSet(16)){calls.DeletePiece(ref local);return;}
        if(piece.IsFlagSet(6))calls.MultiplierCollected(piece);
        if(Rare is not null)
        {
            // 1.5.5 SmallExplodeAt 0x76424 delegates to the extracted
            // CreateGemShards. Its impulse/scale differ from the 1.5.2 leaf.
            CreatePhoenixShards(piece,centerX,centerY,calls.GlobalRandom,calls.AllocateEffect,calls.AddEffect,calls.Atan2);
            piece.Byte(0x165,1);calls.DeletePiece(ref local);return;
        }
        int baseX=SignedFloatWord(piece.X+20f),baseY=SignedFloatWord(piece.Y+20f);
        float dx=((float)baseX-centerX)*.01f,dy=((float)baseY-centerY)*.01f;
        if(dx==0f)dy+=dy;if(dy==0f)dx+=dx;
        for(int i=0;i<5;i++)
        {
            var effect=calls.AllocateEffect(2);var e=effect.Storage;effect.Color(0x60,ExplosionColor(piece.Color));
            double angle=(double)(unchecked((int)calls.GlobalRandom.Next())%100)/800d+(double)i*.503d;
            float speed=(float)(1.2000000476837158d+(double)MathF.Abs(BlitzPointData.RandomFloat(calls.GlobalRandom))*1.2000000476837158d);
            int index=ExplosionTrigIndex(angle);float velocityX=NativeBoardTrig.Cos(index)*speed+dx,velocityY=NativeBoardTrig.Sin(index)*speed;
            velocityY-=2f;velocityY+=dy;e.Float(0x14,velocityX);e.Float(0x18,velocityY);
            if(dx==0f&&dy==0f)
            {
                int n=unchecked(i*SignedDoubleWord((double)(i+120)/120d));
                float scale=(float)SignedDoubleWord(((double)n*480d)*.0009765625d)*1.2f;
                e.Float(8,(float)unchecked(baseX+SignedFloatWord(scale*velocityX))+14f);
                e.Float(0xc,(float)unchecked(baseY+SignedFloatWord(scale*velocityY))+10f);
            }
            else
            {
                float randomAngle=BlitzPointData.RandomFloat(calls.GlobalRandom),randomRadius=BlitzPointData.RandomFloat(calls.GlobalRandom);
                index=ExplosionTrigIndex((double)randomAngle*3.14159d);int radius=SignedDoubleWord((double)randomRadius*22.5d);
                float px=(float)unchecked(baseX+SignedFloatWord((float)radius*NativeBoardTrig.Cos(index)));
                float py=(float)unchecked(baseY+SignedFloatWord((float)radius*NativeBoardTrig.Sin(index)));e.Float(8,px);e.Float(0xc,py);
                angle=calls.Atan2((double)(py-centerY),(double)(px-centerX));angle+=(double)BlitzPointData.RandomFloat(calls.GlobalRandom)*.3d;
                speed=MathF.Abs(BlitzPointData.RandomFloat(calls.GlobalRandom))+3.5f;index=ExplosionTrigIndex(angle);
                e.Float(0x14,NativeBoardTrig.Cos(index)*speed);e.Float(0x18,NativeBoardTrig.Sin(index)*speed-2f);
                e.Float(0x40,(float)(.98d+(double)BlitzPointData.RandomFloat(calls.GlobalRandom)*.005d));
            }
            e.Float(0x80,(float)angle);e.Float(0x30,.06f);e.Float(0x84,BlitzPointData.RandomFloat(calls.GlobalRandom)*.05f);
            double spin=(double)BlitzPointData.RandomFloat(calls.GlobalRandom)*Math.PI;e.Float(0x17c,(float)(spin+spin));
            spin=(double)BlitzPointData.RandomFloat(calls.GlobalRandom)*Math.PI;e.Float(0x180,(float)(spin+spin));
            e.Float(0x184,(float)(((double)MathF.Abs(BlitzPointData.RandomFloat(calls.GlobalRandom))*3d+1d)*.04500000178813934d));
            e.Float(0x188,(float)(((double)MathF.Abs(BlitzPointData.RandomFloat(calls.GlobalRandom))*3d+1d)*.04500000178813934d));
            double fade=MathF.Abs(BlitzPointData.RandomFloat(calls.GlobalRandom));e.Float(0x48,(float)((fade+fade+4d)*-.0025d));
            calls.AddEffect(effect);
        }
        piece.Byte(0x165,1);calls.DeletePiece(ref local);
    }
    private static int ExplosionTrigIndex(double angle)=>Math.Abs(SignedDoubleWord((angle*4096d)/6.28318d)%4096);
    //0x9088 initializes seven colors at0x33cc0c, with white immediately
    // preceding at0x33cbfc. Color-1 is used by special pieces.
    private static NativeColor ExplosionColor(int color)=>color==-1?new(255,255,255,255):HyperColors[color];
}
