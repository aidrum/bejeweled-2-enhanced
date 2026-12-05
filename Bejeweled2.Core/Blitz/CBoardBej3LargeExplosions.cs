namespace Sexy;

// Native process globals0x33ceb8/0x33cebc/0x33cec0. The host owns one state
// across boards; resetting the counters does not erase the coordinate buffer.
public sealed class BlitzExplosionState
{
    public int Count,ShardCount;
    public List<NativePoint> Points {get;}=[];
    public void SetPoint(int index,NativePoint point)
    {while(Points.Count<=index)Points.Add(default);Points[index]=point;}
}

public sealed record BlitzExplosionCalls(MTRand GlobalRandom,Func<int,BlitzEffectData> AllocateEffect,
    Action<BlitzEffectData> AddEffect,Action<BlitzAddPointsRequest> AddPoints,
    Func<CPieceBej3State,CPieceBej3State?,bool> TriggerSpecial,BlitzGameDeletePiece DeletePiece,
    Action<CEffectState> DestroyStorm,Func<double,double,double> Atan2);

public sealed partial class CBoardBej3State
{
    private static readonly NativePoint[] ExplosionOffsets=[new(-1,-1),new(0,-1),new(1,-1),new(-1,0),new(1,0),new(-1,1),new(0,1),new(1,1),new(0,0)]; //0x2ac548.
    private static readonly float[] ExplosionDensity=[1f,.9f,.85f,.8f,.7f,.6f,.5f,.4f,.3f,.28f,.25f,.25f,.25f,.25f,.25f,.25f]; //0x2ac508.

    public void ExplodeAt(int x,int y,BlitzExplosionState state,MTRand global,MTRand local,NativePoint appSize,
        BlitzCollectionCalls collection,Action<BlitzEffectData> addEffect,Func<double,double,double> atan2)=>
        ExplodeAt(x,y,state,new BlitzExplosionCalls(global,type=>BlitzEffectData.CreateNative(type,global),addEffect,collection.AddPoints,
            (piece,source)=>TriggerSpecial(piece,source,local,appSize),(ref CPieceBej3State? piece)=>DeletePiece(ref piece,collection),DestroyLightningStorm,atan2));

    // Complete ExplodeAt0x97f24. Density is selected once after the helper;
    // coordinates use the current global count at each actual allocation.
    public void ExplodeAt(int x,int y,BlitzExplosionState state,BlitzExplosionCalls calls)
    {
        state.Count=0;state.ShardCount=0;BumpColumns(x,y,1f,calls.Atan2);ExplodeAtHelper(x,y,state,calls);
        float density=ExplosionDensity[state.Count>15?15:state.Count],accumulator=0f;
        for(int i=0;i<80;i++)
        {
            accumulator+=density;if(accumulator<1f)continue;accumulator-=1f;
            var effect=calls.AllocateEffect(0);var e=effect.Storage;int radius=SignedDoubleWord((double)i*.5d);
            double angle=(double)(unchecked((int)calls.GlobalRandom.Next())%100)/800d+(double)i*.503d;
            int index=ExplosionTrigIndex(angle);var point=state.Points[unchecked(state.Count-1)];
            e.Float(8,(float)unchecked(point.X+SignedFloatWord((float)radius*NativeBoardTrig.Cos(index))));
            e.Float(0xc,(float)unchecked(point.Y+SignedFloatWord((float)radius*NativeBoardTrig.Sin(index))));
            e.Float(0x38,(float)(radius/10));calls.AddEffect(effect);
        }
    }

    // The two GetPieceAt expansions in0x96fc4 scan native grid rows then
    // columns, using piece rectangles and float conversion of the input ints.
    private CPieceBej3State? ExplosionPieceAt(int x,int y)
    {
        foreach(var p in Grid)if(p is not null&&p.X<=(float)x&&p.Y<=(float)y&&p.X+40f>(float)x&&p.Y+40f>(float)y)return p;
        return null;
    }

    // Complete ExplodeAtHelper0x96fc4. Neighbor shards precede immunity;
    // neighboring flames are scheduled, with the center handled last.
    public void ExplodeAtHelper(int x,int y,BlitzExplosionState state,BlitzExplosionCalls calls)
    {
        var source=ExplosionPieceAt(x,y);int centerX=source is null?x:SignedFloatWord(source.X+20f),centerY=source is null?y:SignedFloatWord(source.Y+20f);
        state.SetPoint(state.Count,new(centerX,centerY));state.Count=unchecked(state.Count+1);
        for(int offsetIndex=0;offsetIndex<9;offsetIndex++)
        {
            var offset=ExplosionOffsets[offsetIndex];int px=unchecked(x+offset.X*40),py=unchecked(y+offset.Y*40);var piece=ExplosionPieceAt(px,py);
            if(piece is null||offsetIndex!=8&&piece.ExplodeDelay!=0)continue;
            float pieceCenterX=piece.X+20f,pieceCenterY=piece.Y+20f;bool flame=false;
            if(offset.X!=0||offset.Y!=0)
            {
                if(Rare is not null)CreatePhoenixShards(piece,(float)x,(float)y,calls.GlobalRandom,calls.AllocateEffect,calls.AddEffect,calls.Atan2);
                else
                {
                int pushX=SignedFloatWord((float)unchecked(px-x)*.013f),pushY=SignedFloatWord((float)unchecked(py-y)*.013f);
                for(int i=0;i<5;i++)
                {
                    var effect=calls.AllocateEffect(2);var e=effect.Storage;effect.Color(0x60,ExplosionColor(piece.Color));
                    double angle=(double)(unchecked((int)calls.GlobalRandom.Next())%100)/800d+(double)i*.503d;
                    float speed=(float)(.6000000238418579d+(double)MathF.Abs(BlitzPointData.RandomFloat(calls.GlobalRandom))*.6000000238418579d);
                    int index=ExplosionTrigIndex(angle);float dx=NativeBoardTrig.Cos(index)*speed+(float)pushX;
                    float sinProduct=NativeBoardTrig.Sin(index)*speed,dy=(float)(((double)sinProduct-.9375d)+(double)(float)pushY);e.Float(0x14,dx);e.Float(0x18,dy);
                    if(pushX==0&&pushY==0)
                    {
                        int n=unchecked(i*SignedDoubleWord((double)(i+60)/60d));float scale=(float)n*1.2f;
                        e.Float(8,(float)unchecked(SignedFloatWord(scale*dx)+SignedFloatWord(pieceCenterX))+14f);
                        e.Float(0xc,(float)unchecked(SignedFloatWord(scale*dy)+SignedFloatWord(pieceCenterY))+10f);
                    }
                    else
                    {
                        // Retained target branch; fixed +/-40 offsets currently
                        // truncate their0.013f pushes to zero before this test.
                        float randomAngle=BlitzPointData.RandomFloat(calls.GlobalRandom),randomRadius=BlitzPointData.RandomFloat(calls.GlobalRandom);
                        index=ExplosionTrigIndex((double)randomAngle*3.14159d);int radius=SignedFloatWord(randomRadius*24f);
                        float ex=(float)unchecked(SignedFloatWord((float)radius*NativeBoardTrig.Cos(index))+SignedFloatWord(pieceCenterX));
                        float ey=(float)unchecked(SignedFloatWord((float)radius*NativeBoardTrig.Sin(index))+SignedFloatWord(pieceCenterY));e.Float(8,ex);e.Float(0xc,ey);
                        angle=calls.Atan2((double)(ey-(float)centerY),(double)(ex-(float)centerX));angle+=(double)BlitzPointData.RandomFloat(calls.GlobalRandom)*.3d;
                        speed=MathF.Abs(BlitzPointData.RandomFloat(calls.GlobalRandom))+3.5f;index=ExplosionTrigIndex(angle);
                        e.Float(0x14,NativeBoardTrig.Cos(index)*speed);e.Float(0x18,NativeBoardTrig.Sin(index)*speed-2f);
                        e.Float(0x40,(float)(.98d+(double)BlitzPointData.RandomFloat(calls.GlobalRandom)*.005d));
                    }
                    e.Float(0x80,(float)angle);e.Float(0x30,.06f);e.Float(0x84,BlitzPointData.RandomFloat(calls.GlobalRandom)*.05f);
                    double spin=(double)BlitzPointData.RandomFloat(calls.GlobalRandom)*Math.PI;e.Float(0x17c,(float)(spin+spin));
                    spin=(double)BlitzPointData.RandomFloat(calls.GlobalRandom)*Math.PI;e.Float(0x180,(float)(spin+spin));
                    e.Float(0x184,(float)(((double)MathF.Abs(BlitzPointData.RandomFloat(calls.GlobalRandom))*3d+1d)*.04500000178813934d));
                    e.Float(0x188,(float)(((double)MathF.Abs(BlitzPointData.RandomFloat(calls.GlobalRandom))*3d+1d)*.04500000178813934d));
                    double fade=MathF.Abs(BlitzPointData.RandomFloat(calls.GlobalRandom));e.Float(0x48,(float)((fade+fade+4d)*-.0025d));calls.AddEffect(effect);
                }
                }
                flame=piece.IsFlagSet(1);
            }
            if(piece.Int(0x16c)!=0)continue;
            if(source is not null)
            {
                piece.MoveCreditId=Math.Max(piece.MoveCreditId,source.MoveCreditId);
                if(source.Int(0x178)==-1){source.Int(0x178,Int(0xd9c));Int(0xd9c,unchecked(Int(0xd9c)+1));}
                piece.Int(0x178,source.Int(0x178));
            }
            if(flame){piece.ExplodeDelay=15;continue;}
            if(piece.IsFlagSet(6)){piece.ExplodeDelay=5;continue;}
            if(piece.IsFlagSet(3))
            {
                int stormIndex=LightningStorms.FindIndex(s=>s.Int(0x34)==piece.Id);
                if(stormIndex>=0)
                {
                    var storm=LightningStorms[stormIndex];
                    if(storm.Int(0x14)==0&&unchecked((uint)storm.Int(0x28))<2)
                    {calls.DestroyStorm(storm);LightningStorms.RemoveAt(stormIndex);piece.Byte(0x164,0);}
                }
                calls.AddPoints(new(SignedFloatWord(piece.X),SignedFloatWord(piece.Y),30,ExplosionColor(piece.Color),piece.Int(0x178),1,1,piece.MoveCreditId));
            }
            if((piece.IsFlagSet(1)||!calls.TriggerSpecial(piece,source))&&piece.CanDestroy)
            {
                piece.Byte(0x165,1);calls.AddPoints(new(SignedFloatWord(piece.X),SignedFloatWord(piece.Y),20,ExplosionColor(piece.Color),piece.Int(0x178),1,1,piece.MoveCreditId));
                CPieceBej3State? local=piece;calls.DeletePiece(ref local);
            }
        }
    }
}
