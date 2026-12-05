using System.Text;

namespace Sexy;

// ARM wchar_t is 32 bits. Keep original units even when a malformed legacy
// profile contains values outside Unicode; CLR text is only a display adapter.
public sealed class NativeWideString
{
    private readonly uint[] units;
    public ReadOnlyMemory<uint> Units=>units;
    public int Length=>units.Length;
    public NativeWideString(IEnumerable<uint> units)=>this.units=units.ToArray();
    public static NativeWideString FromString(string value)
    {
        var units=new List<uint>(value.Length);
        for(int i=0;i<value.Length;i++)
        {
            char c=value[i];
            if(char.IsHighSurrogate(c) && i+1<value.Length && char.IsLowSurrogate(value[i+1]))
                units.Add((uint)char.ConvertToUtf32(c,value[++i]));
            else units.Add(c);
        }
        return new(units);
    }
    public override string ToString()
    {
        var text=new StringBuilder();
        foreach(uint unit in units)
            if(unit<=0xffff)text.Append((char)unit);
            else if(unit<=0x10ffff)text.Append(char.ConvertFromUtf32((int)unit));
            else text.Append('\ufffd');
        return text.ToString();
    }
}
