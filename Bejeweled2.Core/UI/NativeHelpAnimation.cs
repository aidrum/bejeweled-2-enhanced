namespace Sexy;

public readonly record struct NativeHelpKey(int Member,int Tick,int ValueBits,bool Ease,bool Tween);

// Complete Help AnimatePanel0x2ac44, native seven MemberDataChannel<float>
// instances and the Help-specific timeline (original functions noted below).
public sealed class NativeHelpAnimation
{
    public static readonly int[] Members=[0x16c,0x170,0x174,0x178,0x188,0x18c,0x190];
    private NativeKeyInterpolator<float>[] channels=[];
    public readonly float[] Values=new float[8]; // Seven member channels, then native +0x17c.
    public float CoinOffsetX,CoinOffsetY; // +0x184/+0x180, mutated by panel7 Draw, not timeline channels.
    public int LastTick,ElapsedInt,Direction;
    public float ElapsedFloat;
    public bool AtEnd {get;private set;}=true;
    public bool IsRunning=>Direction==1 && !AtEnd; // 0x2e0c4 -> 0x4ed7c.
    public static ReadOnlySpan<int> Durations=>NativeHelpAnimationData.Durations;

    public void Configure(int panel,Action grid,Action<NativeHelpKey>? key=null,Action<int>? registerEvent=null)
    {
        Values[7]=1;grid();Clear();channels=Members.Select(_=>NativeKeyInterpolators.Float()).ToArray();
        int[] t=NativeHelpAnimationData.Times[panel],d=NativeHelpAnimationData.Durations;
        Add(0,t[0],0);Add(0,unchecked(t[0]+d[0]),1);Add(0,t[8],1);Add(0,unchecked(t[8]+d[8]),0);
        Add(1,t[1],1);Add(1,unchecked(t[1]+d[1]),0);
        Add(2,t[2],0);Add(2,unchecked(t[2]+d[2]),1);Add(2,t[5],1);Add(2,unchecked(t[5]+d[5]),0);
        Add(3,t[3],0);Add(3,unchecked(t[3]+d[3]),1);Add(3,t[5],1);Add(3,unchecked(t[5]+d[5]),0);
        Add(4,t[4],0);Add(4,unchecked(t[4]+d[4]),1.5708f); // Target0x3fc90ff9, not Live's pi/2.
        Add(5,t[6],1);Add(5,unchecked(t[6]+d[6]),0);
        Add(6,t[7],0);Add(6,unchecked(t[7]+d[7]),1);
        registerEvent?.Invoke(LastTick);Direction=1;ElapsedInt=0;ElapsedFloat=0;AtEnd=false; // 0x4ed10, event iterator first.
        void Add(int channel,int tick,float value)
        {key?.Invoke(new(Members[channel],tick,BitConverter.SingleToInt32Bits(value),false,true));channels[channel].SetKey(tick,value,false,true);if(LastTick<tick)LastTick=tick;}
    }
    // AbstractTimeline::Clear0x4ed38 plus native Help ownership cleanup. Exit
    // leaves the event iterator untouched; retain its end comparison while
    // destroying the containers. Direction0 gates further application.
    public void Clear(){Direction=0;LastTick=0;ElapsedInt=0;ElapsedFloat=0;channels=[];}
    // Native Help Timeline::Apply0x2dec0 / member Apply0x2df6c.
    public void Apply(){for(int i=0;i<channels.Length;i++)Values[i]=channels[i].Tick(ElapsedFloat);}
    // Complete AbstractTimeline::Update0x4ed90 with Help FireEvents0x2e03c.
    // The sole registered PanelFinished0x25fb8 is a no-op. IsRunning becomes
    // false when its iterator reaches end, so the final Apply happens here.
    public void UpdateInt()
    {
        if(!IsRunning)return;ElapsedInt=unchecked(ElapsedInt+1);
        if(ElapsedInt>=LastTick)AtEnd=true;
        if(!IsRunning){ElapsedFloat=(float)ElapsedInt;Apply();}
    }
    // Complete AbstractTimeline::UpdateF0x4ee08, gated by the same override.
    public void UpdateFloat(float step){if(!IsRunning)return;ElapsedFloat+=step;Apply();}
}
