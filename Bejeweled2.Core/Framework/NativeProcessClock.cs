namespace Sexy;

// Native process clock base0x37f5ec is captured once by mod-init0xcb2c ->
//0xcac4. CFAbsoluteTimeGetCurrent is a platform wall-clock service; supply the
// same epoch on both calls. This is separate from ordinary time(0) seeding.
public sealed class NativeProcessClock
{
    private readonly Func<double> getAbsoluteTime;
    public double StartAbsoluteTime {get;}
    public NativeProcessClock(Func<double> getAbsoluteTime)
    {this.getAbsoluteTime=getAbsoluteTime;StartAbsoluteTime=getAbsoluteTime();}

    // Native duplicate helpers0x19ec48/0x19eae4. VCVT.u32.f64 truncates toward
    // zero and saturates, including negative/NaN ->0 and overflow ->UINT_MAX.
    public uint Milliseconds()
    {
        double value=(getAbsoluteTime()-StartAbsoluteTime)*1000d;
        if(!(value>0d))return 0;
        if(value>=uint.MaxValue)return uint.MaxValue;
        return (uint)value;
    }
}
