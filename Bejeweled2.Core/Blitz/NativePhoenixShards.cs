namespace Sexy;

public sealed partial class CBoardBej3State
{
    // iOS 1.5.5 CreateGemShards 0x72638. Unlike SmallExplodeAt this
    // creates only shards: it neither scores nor deletes the source piece.
    public void CreatePhoenixShards(CPieceBej3State piece,float centerX,float centerY,MTRand global,
        Func<int,BlitzEffectData> allocate,Action<BlitzEffectData> add,Func<double,double,double> atan2)
    {
        int baseX=SignedFloatWord(piece.X+20f),baseY=SignedFloatWord(piece.Y+20f);
        float dx=((float)baseX-centerX)*.01f,dy=((float)baseY-centerY)*.01f;
        if(dx==0f)dy+=dy;if(dy==0f)dx+=dx;
        for(int i=0;i<5;i++)
        {
            var effect=allocate(2);var e=effect.Storage;effect.Color(0x60,ExplosionColor(piece.Color));
            double angle=(double)i*.503d+(double)(unchecked((int)global.Next())%100)/800d;
            float speed=(float)((double)MathF.Abs(BlitzPointData.RandomFloat(global))*.6000000238418579d+.6000000238418579d);
            int index=ExplosionTrigIndex(angle);float vx=NativeBoardTrig.Cos(index)*speed+dx,vy=NativeBoardTrig.Sin(index)*speed;
            vy=vy+-.9375f+dy;e.Float(0x14,vx);e.Float(0x18,vy);
            if(dx==0f&&dy==0f)
            {
                float scale=(float)(SignedDoubleWord((double)(i+60)/60d)*i)*1.2f;
                e.Float(8,(float)unchecked(baseX+SignedFloatWord(scale*vx))+14f);
                e.Float(12,(float)unchecked(baseY+SignedFloatWord(scale*vy))+10f);
            }
            else
            {
                float randomAngle=BlitzPointData.RandomFloat(global);index=ExplosionTrigIndex((double)randomAngle*3.14159d);
                int radius=SignedFloatWord(BlitzPointData.RandomFloat(global)*24f);
                float px=(float)unchecked(baseX+SignedFloatWord((float)radius*NativeBoardTrig.Cos(index)));
                float py=(float)unchecked(baseY+SignedFloatWord((float)radius*NativeBoardTrig.Sin(index)));e.Float(8,px);e.Float(12,py);
                angle=atan2((double)(py-(float)baseY),(double)(px-(float)baseX));angle+=(double)BlitzPointData.RandomFloat(global)*.3d;
                speed=MathF.Abs(BlitzPointData.RandomFloat(global))+3.5f;index=ExplosionTrigIndex(angle);
                e.Float(0x14,NativeBoardTrig.Cos(index)*speed);e.Float(0x18,NativeBoardTrig.Sin(index)*speed-2f);
                e.Float(0x40,(float)((double)BlitzPointData.RandomFloat(global)*.005d+.98d));
            }
            e.Float(0x80,(float)angle);e.Float(0x84,BlitzPointData.RandomFloat(global)*.05f);e.Float(0x30,.06f);
            double spin=(double)BlitzPointData.RandomFloat(global)*Math.PI;e.Float(0x17c,(float)(spin+spin));
            spin=(double)BlitzPointData.RandomFloat(global)*Math.PI;e.Float(0x180,(float)(spin+spin));
            e.Float(0x184,(float)(((double)MathF.Abs(BlitzPointData.RandomFloat(global))*3d+1d)*.04500000178813934d));
            e.Float(0x188,(float)(((double)MathF.Abs(BlitzPointData.RandomFloat(global))*3d+1d)*.04500000178813934d));
            double fade=MathF.Abs(BlitzPointData.RandomFloat(global));e.Float(0x48,(float)((fade+fade+4d)*-.0025d));add(effect);
        }
    }
}
