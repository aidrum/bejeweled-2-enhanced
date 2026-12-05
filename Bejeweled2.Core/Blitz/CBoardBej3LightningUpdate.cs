namespace Sexy;

public sealed record BlitzLightningUpdateCalls(Action<BlitzLightningStormState> UpdateStorm,
    Func<CPieceBej3State,CPieceBej3State?,bool> TriggerSpecial,
    Func<int,BlitzEffectData> AllocateEffect,Action<BlitzEffectData> AddEffect,MTRand GlobalRandom,
    Action<uint> PlaySample,Action<CEffectState> DestroyStorm,Action Refill);

public sealed partial class CBoardBej3State
{
    private static readonly NativePoint[] LightningDirections=[new(1,0),new(-1,0),new(0,1),new(0,-1),new(-1,-1),new(-1,1),new(1,-1),new(1,1)];

    // Complete inferred UpdateLightning0x9de1c body, translated from ARMv7.
    // Storm update0xb0684 and runtime/presentation ownership are explicit calls.
    //64 four-call native sequences compare the complete body with actual
    // effects/activation/construction/empty-vector destruction connected.
    // Own storm update and refill remain declared services in that capture.
    public void UpdateLightning(BlitzLightningUpdateCalls calls)
    {
        float dark=Float(0x10a0)-.02f;Float(0x10a0,dark<0f?0f:dark);
        if(LightningStorms.Any(s=>s.Int(0x28)==7))
        {dark=Float(0x10a0)+.05f;Float(0x10a0,dark>1f?1f:dark);}
        int threshold=0,index=0;
        while(index<LightningStorms.Count)
        {
            var raw=LightningStorms[index];var storm=LightningStormData(raw);calls.UpdateStorm(storm);
            bool done=false;uint type=unchecked((uint)raw.Int(0x28));
            if(type<7)
            {
                bool finished=true;int at=1;
                while(at<storm.PieceIds.Count)
                {
                    var p=Pieces.Find(storm.PieceIds[at]);
                    if(p is not null&&p.CanDestroy&&!p.IsFlagSet(17)&&!p.IsFlagSet(18))
                    {
                        float progress=p.Float(0x160)+.015f;p.Float(0x160,progress);
                        if(progress>=1f)
                        {
                            var source=Pieces.Find(raw.Int(0x34));
                            if(p.Byte(0x164)==0)
                            {
                                if(p.MoveCreditId<raw.Int(0x38))p.MoveCreditId=raw.Int(0x38);
                                p.Int(0x178,raw.Int(0x3c));
                                if(p.IsFlagSet(6))p.ExplodeDelay=5;
                                else if(!calls.TriggerSpecial(p,source)&&p.Byte(0x164)==0)p.ExplodeDelay=1;
                            }
                            storm.PieceIds.RemoveAt(at);at--; // source ID at0 is retained.
                        }
                        else finished=false;
                    }
                    at++;
                }
                float timer=raw.Float(0x44)-.01f;raw.Float(0x44,timer);
                if(timer<=0f)
                {
                    raw.Float(0x44,.1f);int start=type==1?2:0,end=type==0?2:type==4?8:4;
                    var directions=new List<NativePoint>(LightningDirections);
                    if(raw.Int(0x28)==5)
                    {
                        directions.Clear();int distance=raw.Int(0x40),radius=distance<8?distance:7;
                        for(int n=unchecked(-radius);n<=radius;n=unchecked(n+1))
                        {directions.Add(new(n,unchecked(-radius)));directions.Add(new(n,radius));}
                        for(int n=unchecked(1-radius);n<=unchecked(radius-1);n=unchecked(n+1))
                        {directions.Add(new(unchecked(-radius),n));directions.Add(new(radius,n));}
                        end=directions.Count;
                    }
                    int width=type==6?1:0;
                    for(int d=start;d<end;d++)for(int across=-width;across<=width;across++)
                    {
                        var direction=directions[d];int distance=raw.Int(0x28)==5?1:raw.Int(0x40);
                        int x=unchecked((direction.X*distance+direction.Y*across)*40+raw.Int(4));
                        int y=unchecked((direction.Y*distance+direction.X*across)*40+raw.Int(8));
                        var p=ExplosionPieceAt(x,y);
                        if(distance>raw.Int(0x1c)||x<0||x>=320||y<0||y>=320||p is null||p.Byte(0x164)!=0)continue;
                        bool present=false;
                        foreach(var other in LightningStorms)foreach(int id in LightningStormData(other).PieceIds)if(id==p.Id)present=true;
                        if(present)continue;
                        if(p.Float(0x160)==0f)
                        {
                            storm.PieceIds.Add(p.Id);p.Float(0x160,.01f);
                            int absX=direction.X<0?unchecked(-direction.X):direction.X,absY=direction.Y<0?unchecked(-direction.Y):direction.Y;
                            for(int i=0;i<20;i++)
                            {
                                var effect=calls.AllocateEffect(3);var e=effect.Storage;
                                float rx=BlitzPointData.RandomFloat(calls.GlobalRandom)*(float)absX;
                                e.Float(8,(float)x+(rx*40f)/3f);
                                float ry=BlitzPointData.RandomFloat(calls.GlobalRandom)*(float)absY;
                                e.Float(0xc,(float)y+(ry*40f)/3f);
                                e.Float(0x14,(float)SignedDoubleWord(((double)BlitzPointData.RandomFloat(calls.GlobalRandom)*((double)(float)absY+.5d))*10d));
                                e.Float(0x18,(float)SignedDoubleWord(((double)BlitzPointData.RandomFloat(calls.GlobalRandom)*((double)(float)absX+.5d))*10d));
                                calls.AddEffect(effect);
                            }
                        }
                        float shake=p.Float(0x160)<=p.Float(0x230)?p.Float(0x230):p.Float(0x160);
                        p.Float(0x230,shake<1f?shake:1f);finished=false;
                    }
                    if(raw.Int(0x40)==0)calls.PlaySample(0x2f638c); //0x9edd8 -> GOT0x2cd648 ->0x2f638c.
                    raw.Int(0x40,unchecked(raw.Int(0x40)+1));
                    if(raw.Int(0x40)>=raw.Int(0x1c)&&finished)
                    {
                        Float(0x1060,1f);var source=Pieces.Find(storm.PieceIds[0]);
                        if(source is not null)
                        {source.ClearFlag(3);if(source.IsFlagSet(2))calls.TriggerSpecial(source,source);else source.ExplodeDelay=1;}
                        raw.Float(0x30,raw.Float(0x30)-.25f);
                        foreach(var p in Grid)if(p is not null)p.FallVelocity=0f;
                        done=raw.Float(0x30)<=0f;
                    }
                }
            }
            int delay=raw.Int(0x28c);if(delay>0){delay=unchecked(delay-1);raw.Int(0x28c,delay);if(delay==0)done=true;}
            if(done)
            {
                calls.DestroyStorm(raw);LightningStorms.RemoveAt(index);
                if(LightningStorms.Count==0)calls.Refill();
            }
            else
            {
                if(raw.Int(0x14)<threshold)break;threshold=unchecked(threshold+25);index++;
            }
        }
    }
}
