using System.Text.Json;

namespace Sexy;

public sealed record PcEndingPolygon(int[] Vertices,int Color);
public sealed record PcPuzzleEndingData(NativePoint[] Gems,NativePoint[][] Poses,NativePoint[] Lines,PcEndingPolygon[] Polygons,string[] Credits)
{
    public static PcPuzzleEndingData Read(byte[] bytes)
    {
        using var json=JsonDocument.Parse(bytes);var r=json.RootElement;
        NativePoint Pair(JsonElement p)=>new(p[0].GetInt32(),p[1].GetInt32());
        return new(r.GetProperty("gems").EnumerateArray().Select(Pair).ToArray(),
            r.GetProperty("poses").EnumerateArray().Select(p=>p.EnumerateArray().Select(Pair).ToArray()).ToArray(),
            r.GetProperty("lines").EnumerateArray().Select(Pair).ToArray(),
            r.GetProperty("polygons").EnumerateArray().Select(p=>new PcEndingPolygon(p.GetProperty("vertices").EnumerateArray().Select(v=>v.GetInt32()).ToArray(),p.GetProperty("color").GetInt32())).ToArray(),
            r.GetProperty("credits").EnumerateArray().Select(p=>p.GetString()!).ToArray());
    }
}
public sealed class PcEndingGem
{
    public int Color;public float X,Y,Velocity,TargetY;
}

// PC x86 EffectOverlay ending: init0x5b9071, Update0x5b7cda
// ending region0x5b8105..0x5b871a, interpolation0x5b592c/0x5b5960.
// The four authored point poses, edges, polygons and credits are original data.
public sealed class PcPuzzleEnding
{
    // Stack table in0x5b7cda at EBP-0x15c, duration/source/destination/mix%.
    private static readonly (int Duration,int From,int To,int Mix)[] Speech=
    [(50,3,2,0),(50,0,2,0),(70,0,2,0),(13,0,2,100),(12,0,2,0),
     (10,0,1,100),(15,0,1,0),(10,0,1,45),(5,0,1,65),(8,0,1,20),
     (20,0,1,25),(15,0,1,0),(70,0,1,0),(100,0,3,100)];
    public PcPuzzleEndingData Data {get;}
    public List<PcEndingGem> Gems {get;}=[];
    public List<string> SoundEvents {get;}=[];
    public NativePoint[] Points {get;}
    private NativePoint[] morphStart;
    public int Tick,Time,MorphTime,Phase=1,Wait=50,FaceWait=550,Letterbox;
    public float LineReveal,WhiteFlash,FaceAlpha=1,CreditsAlpha=1,Travel,GemX=513,GemY=192;
    private int lastLandingTick;
    public int CompletionAlpha=>Math.Clamp(Time-8200,0,255); // Board Draw0x5a2d15.
    public int MenuAlpha=>Time>=1700?Time<=8200?255:Math.Clamp((Time-8200)/2,0,255):0;
    public int CreditsY=>1650-Time/2; // Overlay Draw0x5b6b31.
    public PcPuzzleEnding(PcPuzzleEndingData data,Func<uint> random,int tick=0)
    {
        Data=data;Tick=tick;Points=(NativePoint[])data.Poses[3].Clone();morphStart=(NativePoint[])Points.Clone();
        foreach(var p in data.Gems)
        {
            // PC Rand0x411020 masks the shared MT result to31 bits. Three
            // ordered draws per gem; integer truncation precedes the Y store.
            int distance=(int)((768-p.Y)*1.25);
            int color=(int)((random()&0x7fffffff)%7);
            int extra=(int)(((random()&0x7fffffff)%1000)/1000d*distance);
            float y=(float)((p.Y-768)*1.25-extra);
            float velocity=(float)((((random()&0x7fffffff)%1000)/1000d)*-1.25);
            Gems.Add(new(){Color=color,X=p.X,Y=y,Velocity=velocity,TargetY=p.Y});
        }
    }
    public void Update()
    {
        Tick=unchecked(Tick+1);
        if(Wait>0)Wait--;
        if(Phase!=0)Time=unchecked(Time+1);
        if(Phase==1&&Wait==0)
        {
            if((Tick&3)==0)Letterbox++;
            if(Letterbox==56){Phase=2;Wait=0;}
        }
        switch(Phase)
        {
            case 2 when Wait==0:
                foreach(var gem in Gems)
                {
                    if(gem.Y>=gem.TargetY)continue;
                    gem.Velocity=(float)(gem.Velocity+.019999999552965164);
                    gem.Y+=gem.Velocity;
                    if(gem.Y>gem.TargetY)
                    {
                        gem.Y=gem.TargetY;
                        if(Tick-lastLandingTick>9){SoundEvents.Add("SOUND_GEM_HIT");lastLandingTick=Tick;}
                    }
                }
                if(Time==760){Phase=3;Wait=0;}
                break;
            case 3 when Wait==0:
                LineReveal=(float)(LineReveal+.014999999664723873);
                if(LineReveal>1){LineReveal=1;Phase=4;Wait=10;}
                break;
            case 4 when Wait==0:
                SoundEvents.Add("SOUND_HYPERGEM_CREATE");WhiteFlash=1;Gems.Clear();Phase=5;Wait=50;break;
            case 5 when Wait==0:Wait=200;Phase=6;break;
            case 6:
                if(Wait==0)
                {
                    MorphTime++;
                    if(MorphTime==180)SoundEvents.Add("SOUND_EXCELLENT");
                    int time=MorphTime,segment=0;
                    while(segment<Speech.Length&&time>0&&time>=Speech[segment].Duration){time-=Speech[segment].Duration;segment++;}
                    if(segment<Speech.Length)
                    {
                        var s=Speech[segment];if(time==0)morphStart=(NativePoint[])Points.Clone();
                        float amount=(float)(time+1)/s.Duration,mix=(float)(s.Mix/100d);
                        for(int i=0;i<Points.Length;i++)
                        {
                            var a=Data.Poses[s.From][i];var b=Data.Poses[s.To][i];
                            double x=a.X*(1d-mix)+b.X*(double)mix,y=a.Y*(1d-mix)+b.Y*(double)mix;
                            Points[i]=Interpolate(morphStart[i].X,morphStart[i].Y,x,y,amount);
                        }
                    }
                }
                if(FaceWait==0)
                {FaceAlpha=(float)(FaceAlpha-.009999999776482582);if(FaceAlpha<=0){FaceAlpha=0;Phase=8;Wait=30;}}
                else FaceWait--;
                break;
        }
        if(Phase==7)
        {if(FaceWait==0){FaceAlpha=(float)(FaceAlpha-.009999999776482582);if(FaceAlpha<=0){FaceAlpha=0;Phase=8;Wait=100;}}}
        else if(Phase==8&&Wait==0)
        {
            Travel=(float)(Travel*.004000000189989805+.003000000026077032+Travel);
            var center=Interpolate(513,192,513,400,Travel);
            float angle=(float)Math.Pow((float)(Travel*12d),1.2f);
            float height=(float)((.5d-Travel)*2d);height=Math.Abs(height);height=(float)(1d-height);
            float radius=(float)((float)Math.Pow(height,.6f)*100d);
            GemX=(float)((float)Math.Sin(angle)*(double)radius+center.X);
            GemY=(float)((float)Math.Cos(angle)*(double)radius+center.Y);
            if(Travel>=1)Phase=9;
        }
        if(Phase!=5&&WhiteFlash>0){WhiteFlash=(float)(WhiteFlash-.009999999776482582);if(WhiteFlash<0)WhiteFlash=0;}
    }
    // Native x87 _ftol truncates after adding0.05 (not nearest rounding).
    private static NativePoint Interpolate(double ax,double ay,double bx,double by,float t)
        =>new((int)(ax*(1d-t)+bx*t+.05),(int)(ay*(1d-t)+by*t+.05));
}
