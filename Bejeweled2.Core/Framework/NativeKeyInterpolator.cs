namespace Sexy;

public readonly record struct NativeKey<T>(int Tick,T Value,bool Ease,bool Tween) where T:struct;

// Native key interpolation (float 0x0004f5b8, point 0x0004f370, int 0x0004f170).
// Live's retained template supplies names; the target's cache/seek and arithmetic
// behavior are authoritative. CLR sorted storage replaces std::_Rb_tree ownership.
public sealed class NativeKeyInterpolator<T>(Func<float,T,T,T> lerp) where T:struct
{
    private readonly SortedList<int,NativeKey<T>> keys=[];
    private int current;
    public NativeEaseFunction EaseFunction {get;}=new();
    public bool EaseFunctionSet {get;private set;}
    public bool Empty=>keys.Count==0;
    public int Count=>keys.Count;
    public int CurrentKey=>keys.Count==0?0:keys.Keys[current];
    public int FirstTick=>keys.Count==0?0:keys.Keys[0];
    public int LastTick=>keys.Count==0?0:keys.Keys[^1];

    // Native Clear (point 0x0004f0f8 / float 0x0004f0b4) retains ease cache.
    public void Clear(){keys.Clear();current=0;}
    // Native SetKey (point 0x0004f9ac / float 0x0004f7a4) selects the inserted
    // or replaced key, including earlier keys. Duplicate timestamps overwrite.
    public void SetKey(int tick,T value,bool ease,bool tween)
    {
        keys[tick]=new(tick,value,ease,tween);current=keys.IndexOfKey(tick);
    }
    public T Tick(float tick)
    {
        if(keys.Count==0)throw new InvalidOperationException("Native callers must check Empty before Tick.");
        bool changed=!EaseFunctionSet;
        int next=current+1;
        while(next<keys.Count && tick>=(float)keys.Keys[next]){current=next;next++;changed=true;}
        while(current>0 && tick<(float)keys.Keys[current]){next=current;current--;changed=true;}
        NativeKey<T> from=keys.Values[current];
        if(next>=keys.Count || tick<(float)from.Tick)return from.Value;
        NativeKey<T> to=keys.Values[next];
        if(changed){EaseFunction.Setup(from.Ease?0:1,to.Ease?0:1,.5f,.5f);EaseFunctionSet=true;}
        if(!to.Tween)return from.Value;
        float elapsed=tick-(float)from.Tick,span=(float)to.Tick-(float)from.Tick;
        return lerp(EaseFunction.Tick(elapsed/span),from.Value,to.Value);
    }
}

public static class NativeKeyInterpolators
{
    public static NativeKeyInterpolator<float> Float()=>new((f,a,b)=>a+f*(b-a));
    public static NativeKeyInterpolator<int> Int()=>new((f,a,b)=>unchecked((int)((float)a+f*unchecked(b-a))));
    public static NativeKeyInterpolator<NativePoint> Point()=>new((f,a,b)=>new(
        unchecked((int)((float)a.X+f*unchecked(b.X-a.X))),unchecked((int)((float)a.Y+f*unchecked(b.Y-a.Y)))));
}
