namespace Sexy;

public readonly record struct NativeAlertKey(bool Integer,int Member,int Tick,int ValueBits,bool Ease,bool Tween);
public sealed record NativeAlertCalls(Action Layout,Action<bool> Disable,Action Present,
    Action<bool> SetVisible,Action Dismiss,Action<int> Completed,
    Action<int,bool,float,float> FadeButton,Action<bool,float,float> FadeText,
    Action<NativeAlertKey>? Key=null,Action<int,int>? Event=null);
public readonly record struct NativeAlertDraw(int Dimmer,int Opacity,NativeSourceRect Box);

// Sexy::Alert, ARMv7 0x51f94/0x51744/0x512cc. CLR storage replaces the
// template's STL containers; original typed interpolation and clocks remain.
public sealed class NativeAlert
{
    private NativeKeyInterpolator<int>[] opacity=[];
    private NativeKeyInterpolator<float>? scale;
    private bool dismissing;
    public bool HasParent,Visible=true,Disabled;
    public int Result=-1,ButtonCount;
    public int Dimmer,Opacity;
    public float Scale;
    public int LastTick,ElapsedInt,Direction;
    public float ElapsedFloat;
    public bool AtEnd {get;private set;}=true;
    public bool IsRunning=>Direction==1 && !AtEnd; // 0x533d8/0x533c0.

    public void Present(NativeAlertCalls calls)
    {
        if(HasParent || IsRunning)return;
        calls.Layout();Disabled=true;calls.Disable(true);
        calls.Present();HasParent=true;Visible=true;calls.SetVisible(true);Result=-1;
        Clear();dismissing=false;opacity=[NativeKeyInterpolators.Int(),NativeKeyInterpolators.Int()];scale=NativeKeyInterpolators.Float();
        Int(0,0,0);Int(0,25,192);Int(1,0,0);Int(1,17,255);
        Float(0,.9f);Float(17,1.04f);Float(25,1f);
        calls.Event?.Invoke(25,0x50de4);Start();
        for(int i=0;i<ButtonCount;i++)calls.FadeButton(i,true,.125f,.25f);
        calls.FadeText(true,.125f,.25f);
        void Int(int index,int tick,int value)
        {opacity[index].SetKey(tick,value,false,true);LastTick=Math.Max(LastTick,tick);calls.Key?.Invoke(new(true,0x128+index*4,tick,value,false,true));}
        void Float(int tick,float value)
        {scale.SetKey(tick,value,true,true);LastTick=Math.Max(LastTick,tick);calls.Key?.Invoke(new(false,0x130,tick,BitConverter.SingleToInt32Bits(value),true,true));}
    }
    public void Dismiss(NativeAlertCalls calls)
    {
        if(!HasParent || IsRunning)return;
        Clear();dismissing=true;opacity=[NativeKeyInterpolators.Int(),NativeKeyInterpolators.Int()];
        Int(0,0,192);Int(0,25,0);Int(1,0,255);Int(1,25,0);Scale=1f;
        calls.Event?.Invoke(25,0x50f2c);Start();
        for(int i=0;i<ButtonCount;i++)calls.FadeButton(i,false,0f,.25f);
        calls.FadeText(false,0f,.25f);
        void Int(int index,int tick,int value)
        {opacity[index].SetKey(tick,value,false,true);LastTick=Math.Max(LastTick,tick);calls.Key?.Invoke(new(true,0x128+index*4,tick,value,false,true));}
    }
    // Dialogoid ButtonDepress 0x54778 stores the result even if the virtual
    // Dismiss call is rejected while either transition is already running.
    public void Button(int result,NativeAlertCalls calls){Result=result;Dismiss(calls);}
    private void Clear(){Direction=0;LastTick=0;ElapsedInt=0;ElapsedFloat=0;opacity=[];scale=null;}
    private void Start(){Direction=1;ElapsedInt=0;ElapsedFloat=0;AtEnd=false;}
    public void Apply()
    {
        if(opacity.Length>0){Dimmer=opacity[0].Tick(ElapsedFloat);Opacity=opacity[1].Tick(ElapsedFloat);}
        if(scale is not null)Scale=scale.Tick(ElapsedFloat);
    }
    public void Update(NativeAlertCalls calls)
    {
        if(!Visible || !IsRunning)return;
        ElapsedFloat+=1f;Apply(); // UpdateF first, unlike Help.
        ElapsedInt=unchecked(ElapsedInt+1);
        if(ElapsedInt>=LastTick)
        {
            // FireEvents executes the callback before advancing its iterator.
            if(dismissing)
            {Visible=false;calls.SetVisible(false);calls.Dismiss();HasParent=false;calls.Completed(Result);}
            else {Disabled=false;calls.Disable(false);}
            AtEnd=true;ElapsedFloat=(float)ElapsedInt;Apply();
        }
    }
    // Complete Alert::Draw 0x50e08. Keep the target's single-precision size
    // arithmetic and truncation before Inflate; target has no extra inset fill.
    public NativeAlertDraw Draw(NativeSourceRect box)
    {
        int dx=(int)(((float)box.Width*Scale-(float)box.Width)*.5f);
        int dy=(int)(((float)box.Height*Scale-(float)box.Height)*.5f);
        return new(Dimmer,Opacity,new(unchecked(box.X-dx),unchecked(box.Y-dy),unchecked(box.Width+dx*2),unchecked(box.Height+dy*2)));
    }
}
