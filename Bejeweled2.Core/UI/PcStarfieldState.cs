namespace Sexy;

public sealed class PcStarfieldStar
{
    public float X,Y,VelocityX,VelocityY,Pulse;
    public int TextIndex;
    public uint Color;
}

// PC StarField: ctor0x5d8ffc, Init0x5d95c7, AddStar0x5d93ee,
// Update0x5d968a and Draw0x5d9096. Both STARFIELD and NETWORK branches.
public sealed class PcStarfieldState
{
    public const int Width=1024,Height=768,NativeCount=1000;
    private readonly List<PcStarfieldStar> stars=[];
    private readonly Func<int> random,crtRandom;
    private readonly int count;
    public bool Network {get;}
    public IReadOnlyList<PcStarfieldStar> Stars=>stars;
    public int Tick {get;private set;}
    public PcStarfieldState(Func<int> random,Func<int> crtRandom,int count=NativeCount,bool network=false)
    {
        this.random=random;this.crtRandom=crtRandom;this.count=count;Network=network;
        // Init draws Y, then X from the31-bit MT; AddStar uses CRT rand.
        for(int i=0;i<count;i++){int y=random()%Height;Add(random()%Width,y);}
    }
    private void Add(int x,int y)
    {
        if(Network)
        {
            int text=crtRandom()&7,depth=crtRandom()%5;
            stars.Add(new(){X=x,Y=y,TextIndex=text,VelocityY=depth switch{0=>1f,1=>1.2f,2=>1.5f,3=>1.8f,_=>2.2f},
                Color=depth switch{0=>0x404040u,1=>0x606060u,2=>0x909090u,3=>0xc0c0c0u,_=>0xffffffu}});
            return;
        }
        int layer=crtRandom()%3;
        stars.Add(new(){X=x,Y=y,VelocityX=layer switch{0=>-.2f,1=>-.6f,_=>-.9f},
            Color=layer switch{0=>0x404040u,1=>0x909090u,_=>0xffffffu}});
    }
    public void Update()
    {
        Tick=unchecked(Tick+1);
        for(int i=0;i<stars.Count;)
        {
            var star=stars[i];star.X+=star.VelocityX;
            if(Network)
            {
                star.Y+=star.VelocityY;
                if(star.Pulse==0&&random()%1000==0)star.Pulse=.00001f;
                if(star.Pulse!=0)
                {star.Pulse=(float)(star.Pulse+.07500000298023224);if(star.Pulse>1)star.Pulse=random()%100>79?0:.00001f;}
            }
            if(Network?star.Y>Height:star.X<=0)stars.RemoveAt(i);else i++;
        }
        // Unlike Init, refills draw only Y; X is the exact right boundary.
        while(stars.Count<count){if(Network)Add(random()%Width,-200);else Add(Width,random()%Height);}
    }
    // Draw reads the caller's update tick, integer-divides by two, and tiles
    // the original nebula at offset-width,offset,offset+width.
    public int NebulaOffset(int width)=>width-(Tick/2)%width-1;
}

// Original PC Visual C CRT rand0x5e8d0b. Kept separate from iOS Darwin
// random and from the MT used for star coordinates.
public sealed class PcCrtRandom(uint seed=1)
{
    private uint state=seed;
    public int Next(){state=unchecked(state*0x343fdu+0x269ec3u);return (int)(state>>16&0x7fff);}
}
