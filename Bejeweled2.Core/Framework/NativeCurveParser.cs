namespace Sexy;

// Ownership of native process-wide curve cache map0x2f5da8. The key is the
// encoded point-data suffix alone, even when flags/ranges differ.
public sealed class NativeCurveCacheStore
{
    public static NativeCurveCacheStore Shared {get;}=new();
    private readonly Dictionary<string,NativeCurveCache> records=new(StringComparer.Ordinal);
    internal NativeCurveCache GetOrAdd(string key,out bool added)
    {if(records.TryGetValue(key,out var value)){added=false;return value;}value=new();records.Add(key,value);added=true;return value;}
}

// Managed identity for a native const char** source. Replacing Value with a
// different string object changes the pointer identity even for equal bytes.
public sealed class NativeCurveDefinition(string value)
{public string Value {get;set;}=value;}

public sealed partial class NativeCurveValue
{
    public NativeCurveCacheStore CacheStore {get;set;}=NativeCurveCacheStore.Shared;
    public NativeCurveDefinition? DataSource {get;set;} // native +0x20
    private string? currentData; // native +0x24, char* identity

    // Native direct SetCurve0x1bf5c. Cache parse retains Mode/InMin/previous
    // values and constructor fields not explicitly overwritten by target.
    public void SetCurve(string definition,NativeCurveValue? linked=null)
    {
        DataSource=null;currentData=null;LinkedVal=linked;data.Int(0x20,0);data.Int(0x24,0);data.Int(0x2c,0);Triggered=false;
        if(GetAppUpdateCount?.Invoke() is int tick)InitAppUpdateCount=tick;
        Ramp=6;ParseDataString(definition);InVal=InMin;
    }

    // Native data-pointer check0x1aee0. Parsing does not reset InVal here.
    public bool CheckCurveChange()
    {
        if(DataSource is null||ReferenceEquals(DataSource.Value,currentData))return false;
        currentData=DataSource.Value;ParseDataString(currentData);return true;
    }

    // ParseDataString0x198e0. All numeric words narrow double->float->double.
    // Native byte encoding skips backslash and uses radix90; spaces add0.1f.
    public void ParseDataString(string definition)
    {
        IncRate=0d;OutMin=0d;OutMax=1d;SingleTrigger=false;NoClip=false;OutputSync=false;IsHermite=false;AutoInc=false;
        int version=definition.Length>0&&definition[0] is 'a' or 'b'?definition[0]-'a':0,cursor=1;
        if(version>=1)
        {
            int flags=DecodeChar(definition.Length>1?definition[1]:'\0');NoClip=(flags&1)!=0;SingleTrigger=(flags&2)!=0;OutputSync=(flags&4)!=0;IsHermite=(flags&8)!=0;AutoInc=(flags&16)!=0;cursor=2;
        }
        if(!ReadNumber(out double min)){IsHermite=true;return;}OutMin=min;
        if(!ReadNumber(out double max))return;OutMax=max;
        if(!ReadNumber(out double rate))return;IncRate=rate;
        if(version>=1){if(!ReadNumber(out double inputMax))return;InMax=inputMax;}
        string suffix=definition[cursor..];
        CacheRecord=CacheStore.GetOrAdd(suffix,out bool added);data.Int(0x30,0); // managed cache ownership
        if(added)
        {
            var points=new List<NativeCurvePoint>();int at=0;float x=0f;
            while(at<suffix.Length)
            {
                float y=(float)DecodeChar(suffix[at++])/90f,angle=0f;
                if(IsHermite){int packed=unchecked((DecodeChar(suffix[at])*90+DecodeChar(suffix[at+1]))*90+DecodeChar(suffix[at+2]));angle=((float)packed*360f)/729000f;at+=3;}
                points.Add(new(x,y,angle));
                while(at<suffix.Length)
                {
                    char c=suffix[at++];if(c==' '){x=x+.1f;continue;}
                    float next=((float)DecodeChar(c)/90f)*.1f+x;x=next<1f?next:1f;break;
                }
            }
            var cache=CacheRecord;NativeCurveTable.Generate(points,cache.Table,NoClip);cache.SourceDefinition=definition;
            foreach(var point in points)cache.Points.Add(new(point.X,point.Y,Tan((point.AngleDegrees*3.1415927f)/180f)));
            cache.Rebuild();
        }
        bool ReadNumber(out double value)
        {
            int comma=definition.IndexOf(',',Math.Min(cursor,definition.Length));value=0d;if(comma<0)return false;
            ParseNumber(definition.AsSpan(cursor,comma-cursor),out double number);value=(float)number;cursor=comma+1;return true;
        }
    }
    private static int DecodeChar(char character)
    {int c=unchecked((sbyte)(byte)character);if(c>91)c=unchecked((sbyte)(c-1));return c-35;}

    // Sexy::StringToDouble0x10ccb8: decimal digits, optional '-' and '.',
    // no whitespace/plus/exponent. Per-digit double order is authoritative.
    public static bool ParseNumber(ReadOnlySpan<char> text,out double value)
    {
        value=0d;if(text.Length==0)return false;bool negative=text[0]=='-';int at=negative?1:0;
        if(at==text.Length){value=-value;return true;}
        while(at<text.Length&&text[at]>='0'&&text[at]<='9')
        {value=(text[at]-'0')+value*10d;at++;}
        if(at==text.Length){if(negative)value=-value;return true;}
        if(text[at]=='.')
        {
            at++;double factor=.1d;
            while(at<text.Length&&text[at]>='0'&&text[at]<='9')
            {value=value+(text[at]-'0')*factor;factor=factor/10d;at++;}
            if(at==text.Length){if(negative)value=-value;return true;}
        }
        value=0d;return false;
    }
}
