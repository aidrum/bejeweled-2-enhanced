namespace Sexy;

// PC BejBlitz.exe1.0.6.4034. These are presentation controls, never board rules.
// Update0x41b97b uses actual score;0x41c5e2 uses the smoothed score+d38.
public static class PcBlitzMusic
{
    // The PC music threshold is expressed in its1200-unit reference canvas.
    // Mobile UI dimensions must not change the score at which layers appear.
    public static double MixInput(int score)=>Math.Min(.9900000095367432d,score/250000d);
    // FSQRT0x6d256c, divide7/add96, truncate0x6d2070, clamp0x44d920.
    public static int Tempo(int displayedScore)=>Math.Clamp((int)(Math.Sqrt(displayedScore)/7d+96d),0,255);
    // List parser0x44d9d0 subtracts one from BOTH Tracks and RowSync values.
    public static int[] ParseList(string text)=>text.Split(',').Select(value=>int.Parse(value,System.Globalization.CultureInfo.InvariantCulture)-1).Where(value=>value>=0).ToArray();
    public static double ChannelGain(double curveOutput)=>(float)(int)(curveOutput*100d)/100f; //0x44d834 ->0x63c1e0.
}
