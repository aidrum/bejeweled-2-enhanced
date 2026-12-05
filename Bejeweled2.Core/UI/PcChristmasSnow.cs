namespace Sexy;

// PC0x5ab4d7 creates type5 effects;0x598525 draws white2x2 squares.
// The native random helper0x5946f6 returns (MT%1000-500)/500f.
public sealed class PcChristmasSnow(Func<int> random)
{
    public sealed class Flake {public float X,Y,Speed;}
    private readonly List<Flake> flakes=[];
    public IReadOnlyList<Flake> Flakes=>flakes;
    public void Update(bool emit)
    {
        for(int i=0;i<flakes.Count;)
        {var p=flakes[i];p.Y+=p.Speed;if(p.Y>=768){flakes[i]=flakes[^1];flakes.RemoveAt(flakes.Count-1);}else i++;}
        if(emit&&(random()&1)==0)
        {int x=random()&1023;float speed=(random()%1000-500)/500f*.25f+.5f;flakes.Add(new(){X=x,Y=-2,Speed=speed});}
    }
    public void Clear()=>flakes.Clear();
}
