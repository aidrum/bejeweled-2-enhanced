namespace Sexy;

public sealed record BlitzStormRuntimeCalls(MTRand LocalRandom,MTRand GlobalRandom,NativePoint AppSize,
    Func<CPieceBej3State,CPieceBej3State?,bool> TriggerSpecial,Action<uint> PlaySample,Action<BlitzMatchSound> PlayPanned,
    Func<double,double,double> Atan2,Func<double,double> Cos,Func<double,double> Sin);

public sealed partial class BlitzLightningStormState
{
    // Complete own Update0xb0684.40 eight-frame native board sequences and
    //16 eight-frame main sequences compare this complete connected chain.
    public void UpdateNative(BlitzStormRuntimeCalls calls)
    {
        Storage.Int(0x14,unchecked(Storage.Int(0x14)+1));CurveAt(0x6c).IncInVal();CurveAt(0x144).IncInVal();
        if(Storage.Int(0x28)==6&&CurveAt(0x144).CheckInThreshold(1.6d))calls.PlayPanned(new(0x2f634c,0,0));
        float alpha=Storage.Float(0x288)-.01f;Storage.Float(0x288,alpha<=0f?0f:alpha);
        int type=Storage.Int(0x28);if(type==7)UpdateHypergem(calls);else if(type==2||type==4)UpdateLines(calls);
    }

    // Original AddLightning0xaf6fc,0x8c-byte paired8-vertex strip. Native
    // coefficient words differ from recomputing all weights as1-t.
    public CEffectState AddLightning(int x0,int y0,int x1,int y1,BlitzStormRuntimeCalls calls)
    {
        var line=new CEffectState(0x8c);float dx=(float)unchecked(x1-x0),dy=(float)unchecked(y1-y0);
        float angle=(float)calls.Atan2((double)dy,(double)dx)-1.570795f;
        float xx=dx*dx,yy=dy*dy;double length=(double)MathF.Sqrt(xx+yy);
        line.Float(0x84,(float)((calls.Cos((double)angle)*length)*(double).4f));
        line.Float(0x88,(float)((length*calls.Sin((double)angle))*(double).4f));
        uint[] a=[0x3f800000,0x3f5b6db7,0x3f36db6e,0x3f124924,0x3edb6db6,0x3e924924,0x3e124924,0];
        uint[] b=[0,0x3e124925,0x3e924925,0x3edb6db7,0x3f124925,0x3f36db6e,0x3f5b6db7,0x3f800000];
        for(int i=0;i<8;i++)
        {
            float start=BitConverter.Int32BitsToSingle(unchecked((int)a[i])),end=BitConverter.Int32BitsToSingle(unchecked((int)b[i]));
            float x=i==0?(float)x0+(float)x1*0f:i==7?(float)x0*0f+(float)x1:(float)x0*start+(float)x1*end;
            float y=i==0?(float)y0+(float)y1*0f:i==7?(float)y0*0f+(float)y1:(float)y0*start+(float)y1*end;
            line.Float(i*16,x);line.Float(i*16+4,y);line.Float(i*16+8,x);line.Float(i*16+12,y);
        }
        Lightning.Add(line);return line;
    }

    // Complete UpdateLightning0xb01f4 on the storm itself. This is distinct
    // from the board's wave scheduling0x9de1c.
    private void UpdateLines(BlitzStormRuntimeCalls calls)
    {
        if(Storage.Int(0x28c)>0)return;
        int landscape=calls.AppSize.X>calls.AppSize.Y?1:0;
        if(Storage.Int(0x290)!=landscape)
        {
            Lightning.Clear();Storage.Int(0x24,0);Storage.Int(0x290,landscape);
            Storage.Int(4,unchecked(Board.Int(0x100)+20+Storage.Int(0xc)*40));
            Storage.Int(8,unchecked(Board.Int(0x104)+20+Storage.Int(0x10)*40));
        }
        if(Storage.Int(0x24)<9)
        {
            int y=Storage.Int(8);float a=Random(calls),b=Random(calls),c=Random(calls),d=Random(calls);
            int edge=landscape!=0?0x124:0x118;
            AddLightning(Word(a*-5f+0f),Word((float)y+b*10f),Word((float)unchecked(edge+40)+c*5f),Word((float)y+d*-10f),calls);
            Storage.Int(0x24,unchecked(Storage.Int(0x24)+1));
        }
        if(Storage.Int(0x24)<9)
        {
            int x=Storage.Int(4);float a=Random(calls),b=Random(calls),c=Random(calls),d=Random(calls);
            int edge=landscape!=0?0x118:0x125;
            AddLightning(Word((float)x+a*10f),Word(b*-5f+0f),Word((float)x+c*-10f),Word((float)unchecked(edge+40)+d*5f),calls);
            Storage.Int(0x24,unchecked(Storage.Int(0x24)+1));
        }
        UpdateGeometry(calls,false);
    }

    // Complete hypergem update0xafa20. In particular, the candidate distance
    // accumulator never changes in the target; preserve its last-candidate
    // selection rather than substituting Live's corrected nearest selection.
    private void UpdateHypergem(BlitzStormRuntimeCalls calls)
    {
        if(Storage.Int(0x28c)>0)return;
        int landscape=calls.AppSize.X>calls.AppSize.Y?1:0;
        if(Storage.Int(0x290)!=landscape){Lightning.Clear();Storage.Int(0x24,0);Storage.Int(0x290,landscape);}
        var candidates=new List<CPieceBej3State>();var recent=new List<CPieceBej3State>();var active=new List<CPieceBej3State>();bool exploding=false;
        foreach(var p in Board.Grid)
        {
            if(p is null)continue;if(p.ExplodeDelay>0)exploding=true;
            if(p.Byte(0x15c)==0)
            {
                if((p.Color==Storage.Int(0x18)||Storage.Int(0x18)==-1)&&p.Y>-40f&&!p.HasDetonatorOrScramble())candidates.Add(p);
                continue;
            }
            float progress=p.Float(0x160)+(p.IsFlagSet(2)?.01f:.015f);p.Float(0x160,progress);
            if(!(progress>1f)){if((double)progress<.04d)recent.Add(p);active.Add(p);continue;}
            if(p.MoveCreditId<Storage.Int(0x38))p.MoveCreditId=Storage.Int(0x38);
            if(!calls.TriggerSpecial(p,Board.Pieces.Find(Storage.Int(0x34))))p.ExplodeDelay=1;
        }
        int divisor=20/unchecked(active.Count+1)+5;if(Storage.Int(0x18)==-1)divisor/=2;
        if(candidates.Count>0&&(Lightning.Count==0||calls.LocalRandom.Next()%(uint)divisor==0))
        {
            CPieceBej3State? source=recent.Count>0?recent[(int)(calls.LocalRandom.Next()%(uint)recent.Count)]:active.Count>0?active[(int)(calls.LocalRandom.Next()%(uint)active.Count)]:null;
            CPieceBej3State target;
            if(source is null)target=candidates[(int)(calls.LocalRandom.Next()%(uint)candidates.Count)];
            else
            {
                CPieceBej3State? picked=null;foreach(var p in candidates)
                {int dx=Abs(unchecked(p.Col-source.Col)),dy=Abs(unchecked(p.Row-source.Row));if(Math.Min(dx,dy)!=int.MaxValue)picked=p;}
                target=picked!;
                AddLightning(unchecked(Word(target.X)+20),unchecked(Word(target.Y)+20),unchecked(Word(source.X)+20),unchecked(Word(source.Y)+20),calls);
                calls.PlaySample(0x2f6390);
            }
            target.Byte(0x15c,1);
        }
        UpdateGeometry(calls,true);
        if(!exploding&&candidates.Count==0&&active.Count==0&&Lightning.Count==0)
        {foreach(var p in Board.Grid)if(p is not null)p.FallVelocity=0f;Storage.Int(0x28c,50);}
    }

    // Shared transcription of the two native vertex loops, with their
    // different envelope/displacement/jitter constants and global draw order.
    private void UpdateGeometry(BlitzStormRuntimeCalls calls,bool hypergem)
    {
        int at=0;while(at<Lightning.Count)
        {
            var line=Lightning[at];float pct=line.Float(0x80)+.012f;line.Float(0x80,pct);
            if(pct>1f){Lightning.RemoveAt(at);continue;}
            float bend=0f;if(hypergem){float value=(1f-pct)*-3f+1f;bend=value<=0f?0f:value;}
            if((Storage.Int(0x14)&3)==0)
            {
                float x0=line.Float(0),y0=line.Float(4),x1=line.Float(0x70),y1=line.Float(0x74);
                for(int i=0;i<8;i++)
                {
                    float t=(float)i/7f,one=1f-t,envelope=1f-MathF.Abs(t*-2f+1f);
                    float baseX=one*x0+x1*t,baseY=y0*one+y1*t;
                    float rx=Random(calls)*(hypergem?40f:10f),ry;
                    if(hypergem)rx+=bend*line.Float(0x84);
                    float x=baseX+rx*envelope;ry=Random(calls)*(hypergem?40f:10f);
                    if(hypergem)ry+=bend*line.Float(0x88);
                    float y=baseY+ry*envelope;int offset=i*16;
                    if(i==0||i==7){line.Float(offset,x);line.Float(offset+4,y);line.Float(offset+8,x);line.Float(offset+12,y);}
                    else
                    {
                        float jitter=hypergem?8f:6f;line.Float(offset,Random(calls)*jitter+x);line.Float(offset+4,Random(calls)*jitter+y);
                        line.Float(offset+8,Random(calls)*jitter+x);line.Float(offset+12,Random(calls)*jitter+y);
                    }
                }
            }
            at++;
        }
    }
    private static float Random(BlitzStormRuntimeCalls calls)=>BlitzPointData.RandomFloat(calls.GlobalRandom);
    private static int Abs(int value)=>value<0?unchecked(-value):value;
}
