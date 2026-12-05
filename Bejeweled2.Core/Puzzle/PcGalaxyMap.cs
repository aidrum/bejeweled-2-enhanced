namespace Sexy;

public enum PcGalaxyMapSelection { None, Selected, Locked, Activate }

// PC x86 GalaxyMap: Build0x5bd50a, GetMoonPosition0x5bac12,
// planet/moon hit tests0x5bac5c/0x5bad42, MouseDown0x5bc2fe,
// Update0x5bae99. Coordinates exclude the PC window's (242,200) origin.
public sealed class PcGalaxyMap
{
    private static readonly NativePoint[] MoonOffsets=[new(-12,-18),new(-23,12),new(5,34),new(31,12),new(21,-18)];
    private readonly NativePoint[] positions;
    private readonly int[] ratings;
    public int Current {get;}
    public int Selected {get;private set;}
    public float[] Highlights {get;}=new float[80];
    public PcGalaxyMap(IEnumerable<NativePoint> positions,IEnumerable<int> ratings,int current)
    {
        this.positions=positions.ToArray();this.ratings=ratings.ToArray();
        if(this.positions.Length!=17||this.ratings.Length!=80||current is <0 or >=80)throw new ArgumentException("Invalid original galaxy data.");
        Current=Selected=current;
    }
    public int SolvedCount(int planet)=>ratings.Skip(planet*5).Take(5).Count(r=>r!=0);
    // Build carries the preceding planet's four-of-five flag into the next
    // entry; MouseDown checks that same preceding flag, not a new rule.
    public bool Unlocked(int planet)=>planet==0||SolvedCount(planet-1)>=4;
    public bool Solved(int planet,int moon)=>ratings[planet*5+moon]!=0;
    public NativePoint PlanetPosition(int planet)=>positions[planet];
    public NativePoint MoonPosition(int planet,int moon)=>new(positions[planet].X+MoonOffsets[moon].X,positions[planet].Y+MoonOffsets[moon].Y);
    public int HitPlanet(int x,int y)
    {
        for(int i=0;i<16;i++)if(Hit(positions[i],14,x,y))return i;
        return -1; // Final El Sol has no moons and is excluded by the PC hit test.
    }
    public int HitMoon(int x,int y)
    {
        for(int p=0;p<16;p++)for(int m=0;m<5;m++)if(Hit(MoonPosition(p,m),9,x,y))return p*5+m;
        return -1;
    }
    private static bool Hit(NativePoint origin,int radius,int x,int y)
    {int dx=x-origin.X-radius,dy=y-origin.Y-radius;return Math.Sqrt(dx*dx+dy*dy)<=radius+2;}
    public PcGalaxyMapSelection SelectAt(int x,int y)
    {
        int moon=HitMoon(x,y),planet=HitPlanet(x,y);
        if(moon==-1){moon=Selected;if(planet!=moon/5)moon=planet*5;}
        if(moon<0)return PcGalaxyMapSelection.None;
        if(moon==Selected)return PcGalaxyMapSelection.Activate;
        if(!Unlocked(moon/5))return PcGalaxyMapSelection.Locked;
        Selected=moon;return PcGalaxyMapSelection.Selected;
    }
    public void Update()
    {
        for(int i=0;i<Highlights.Length;i++)Highlights[i]=i==Selected?Math.Min(1,Highlights[i]+.05f):Math.Max(0,Highlights[i]-.03f);
    }
}
