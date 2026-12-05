namespace Sexy;

// The target's 0x6c-byte CurvedVal: ramps, cache evaluation and input/time/link
// behavior, encoded parsing and spline-table generation. The older imported
// framework CurvedVal is not layout-compatible.
public sealed partial class NativeCurveValue
{
    private readonly CEffectState data;
    public int Mode {get=>data.Int(0);set=>data.Int(0,value);}
    public int Ramp {get=>data.Int(4);set=>data.Int(4,value);}
    public double IncRate {get=>data.Double(8);set=>data.Double(8,value);}
    public double OutMin {get=>data.Double(0x10);set=>data.Double(0x10,value);}
    public double OutMax {get=>data.Double(0x18);set=>data.Double(0x18,value);}
    public int InitAppUpdateCount {get=>data.Int(0x28);set=>data.Int(0x28,value);}
    public double CurOutVal {get=>data.Double(0x34);private set=>data.Double(0x34,value);}
    public double PrevOutVal {get=>data.Double(0x3c);private set=>data.Double(0x3c,value);}
    public double InMin {get=>data.Double(0x44);set=>data.Double(0x44,value);}
    public double InMax {get=>data.Double(0x4c);set=>data.Double(0x4c,value);}
    public bool SingleTrigger {get=>data.Byte(0x55)!=0;set=>data.Byte(0x55,value?(byte)1:(byte)0);}
    public bool NoClip {get=>data.Byte(0x54)!=0;set=>data.Byte(0x54,value?(byte)1:(byte)0);}
    public bool OutputSync {get=>data.Byte(0x56)!=0;set=>data.Byte(0x56,value?(byte)1:(byte)0);}
    public bool Triggered {get=>data.Byte(0x57)!=0;private set=>data.Byte(0x57,value?(byte)1:(byte)0);}
    public bool AutoInc {get=>data.Byte(0x59)!=0;set=>data.Byte(0x59,value?(byte)1:(byte)0);}
    public bool IsHermite {get=>data.Byte(0x58)!=0;set=>data.Byte(0x58,value?(byte)1:(byte)0);}
    public double PrevInVal {get=>data.Double(0x5c);private set=>data.Double(0x5c,value);}
    public double InVal {get=>data.Double(0x64);set=>data.Double(0x64,value);}
    public NativeCurveValue? LinkedVal {get;set;} // Native +0x2c, managed ownership.
    public NativeCurveCache? CacheRecord {get;set;} // Native +0x30, managed ownership.
    public Func<int?>? GetAppUpdateCount {get;set;}
    public Func<double,double> Sin {get;set;}=Math.Sin;
    public Func<double,double> Cos {get;set;}=Math.Cos;
    public Func<float,float> Tan {get;set;}=MathF.Tan;
    public byte[] CopyNativeState()=>data.CopyNativeState();

    // ARMv7 0x00019248. Other constructor writes are zero in fresh storage.
    public NativeCurveValue(){data=new(0x6c);OutMax=1;InMax=1;}
    // Embedded native values share the owning piece/board storage. Construction
    // of that record is performed by the translated owner's constructor.
    internal NativeCurveValue(CEffectState storage){data=storage;}

    // Complete constructor0x19248 into supplied storage. Native padding at
    // +0x5a/+0x5b is untouched, including in patterned owner allocations.
    public void ConstructNative()
    {
        for(int i=0;i<0x6c;i++)if(i!=0x5a&&i!=0x5b)data.Byte(i,0);
        OutMax=1d;InMax=1d;LinkedVal=null;CacheRecord=null;DataSource=null;currentData=null;
    }

    // ARMv7 0x000192e8. IncRate, previous values and mode are retained.
    public void SetConstant(double value)
    {
        Triggered=false;LinkedVal=null;data.Int(0x2c,0);InVal=0;InMax=0;Ramp=1;InMin=0;OutMax=value;OutMin=value;
    }

    // ARMv7 0x0001b95c. Live is a source/naming aid; use fmod semantics (%),
    // and the original float-normalized ping-pong fold and double operation order.
    public double GetInVal()
    {
        double value=InVal;
        if(LinkedVal is {} linked)value=linked.OutputSync?linked.GetOutVal():linked.GetInVal();
        else if(AutoInc)
        {
            if(GetAppUpdateCount?.Invoke() is int tick)value=InMin+unchecked(tick-InitAppUpdateCount)*IncRate;
            if(Mode==1 || Mode==2)value=InMin+(value-InMin)%(InMax-InMin);
            else if(value>InMax)value=InMax;
        }
        if(Mode==2)
        {
            double span=InMax-InMin;
            double percent=(float)((value-InMin)/span);
            if(percent<=.5)value=InMin+span*(percent+percent);
            else value=InMin+span*((1.0-percent)+(1.0-percent));
        }
        return value;
    }

    // ARMv7 0x0001b0c4, ramps 0..5 and default. These correspond to Live's
    // NONE/LINEAR/SLOW_TO_FAST/FAST_TO_SLOW/SLOW_FAST_SLOW/FAST_SLOW_FAST.
    public double Evaluate(double input)
    {
        const double pi=3.14159;
        double angle,range=OutMax-OutMin;
        switch(Ramp)
        {
            case 0:case 1:
                if(Mode==2)
                {
                    double position=input-InMin,span=InMax-InMin;
                    double percent=position>span*.5?1.0-position/span:position/span;
                    double value=percent*range;
                    return OutMin+(value+value); // Native doubles the product before adding OutMin.
                }
                return InMin==InMax?OutMin:OutMin+((input-InMin)/(InMax-InMin))*range;
            case 2:
                angle=((input-InMin)/(InMax-InMin))*pi*.5;if(Mode==2)angle+=angle;
                if(angle>1.570795)angle=pi-angle;
                return OutMin+(1.0-Cos(angle))*range;
            case 3:
                angle=((input-InMin)/(InMax-InMin))*pi*.5;if(Mode==2)angle+=angle;
                return OutMin+Sin(angle)*range;
            case 4:
                angle=((input-InMin)/(InMax-InMin))*pi;if(Mode==2)angle+=angle;
                return OutMin+(1.0-Cos(angle))*.5*range;
            case 5:
                angle=((input-InMin)/(InMax-InMin))*pi;if(Mode==2)angle+=angle;
                if(angle>pi)angle=6.28318-angle;
                if(angle<1.570795)return OutMin+Sin(angle)*.5*range;
                return OutMin+(2.0-Sin(angle))*.5*range;
            case 6:return EvaluateCache(input);
            default:return OutMin;
        }
    }

    // ARMv7 0x1b0c4 case6, including the original data-pointer change check.
    // Cache records come from the translated parser/table generator or explicit
    // decoded native input in isolated captures.
    private double EvaluateCache(double input)
    {
        CheckCurveChange();var cache=CacheRecord;if(cache is null||InMax-InMin==0d)return 0d;
        float percent=(float)((input-InMin)/(InMax-InMin));if(percent>1f)percent=1f;
        if(Mode==2)percent=percent>.5f?(1f-percent)+(1f-percent):percent+percent;
        if(!IsHermite)
        {
            float position=percent*8191f;int index=(int)position;
            float value;
            if(index==8191)value=cache.Table[index];
            else{float part=position-index;value=cache.Table[index]*(1f-part)+cache.Table[index+1]*part;}
            return OutMin+(double)value*(OutMax-OutMin);
        }
        double result=OutMin+(double)cache.EvaluateHermite(percent)*(OutMax-OutMin);
        if(!NoClip)
        {
            if(OutMax<=OutMin)
            {if(!(result<=OutMin))result=OutMin;if(result<OutMax)result=OutMax;}
            else {if(!(OutMin<=result))result=OutMin;if(OutMax<result)result=OutMax;}
        }
        return result;
    }

    // ARMv7 0x0001bbb0 and 0x0001bbdc. Source GetOutVal updates the cached
    // output, and increment evaluates before changing the input, as in iOS.
    public double GetOutVal()=>CurOutVal=Evaluate(GetInVal());
    public bool IsInitialized=>Ramp!=0; //0x19338.
    public bool HasBeenTriggered() //0x1baf8, including AutoInc's stored flag.
    {if(AutoInc)Triggered=GetInVal()==InMax;return Triggered;}
    //0x1bb38. AutoInc uses a1.5-rate interval; preserve the native comparisons.
    public bool CheckInThreshold(double value)
    {
        double current=InVal,previous=PrevInVal;
        if(AutoInc){current=GetInVal();previous=current+IncRate*-1.5d;}
        if(value<=previous)return false;return !(current<value);
    }
    public bool IncInVal() //0x1be38: a stopped channel does not evaluate.
    {double rate=IncRate;return rate!=0d&&IncInVal(rate);}
    public bool IncInVal(double delta)
    {
        double output=Evaluate(GetInVal());
        PrevInVal=InVal;InVal+=delta;CurOutVal=output;PrevOutVal=output;
        return ClampInput();
    }

    // ARMv7 0x0001bd04. The supplied input becomes both previous/current
    // input, and this call resets the one-shot trigger before clamping.
    public bool SetInVal(double value)
    {
        double output=Evaluate(GetInVal());
        PrevInVal=value;Triggered=false;InVal=value;CurOutVal=output;PrevOutVal=output;
        return ClampInput();
    }

    private bool ClampInput()
    {
        CheckCurveChange();
        if(Mode==0)
        {
            if(InVal<InMin)InVal=InMin;
            else if(InVal>InMax)InVal=InMax;
            else return true;
            if(!Triggered){Triggered=true;return false;}
            return SingleTrigger;
        }
        if((Mode==1 || Mode==2) && (InVal>InMax || InVal<InMin))
        {
            double span=InMax-InMin;
            InVal=InMin+((InVal-InMin)+span)%span;
        }
        return true;
    }
}
