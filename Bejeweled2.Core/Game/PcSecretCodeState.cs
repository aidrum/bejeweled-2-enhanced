namespace Sexy;

public enum PcImageCode { ColorSwap, BlackAndWhite, GreenScreen, AmberScreen }
public enum PcSecretBackdrop { Normal, Starfield, Network }

// PC Board::KeyChar0x59d5df and pixel callbacks0x595a69..0x595ba3.
// Cosmetic, session-only state; never part of a board/profile save.
public sealed class PcSecretCodeState
{
    private readonly List<PcImageCode> imageCodes=[];
    public IReadOnlyList<PcImageCode> ImageCodes=>imageCodes;
    public bool NoFrame {get;private set;}
    public bool Oldskool {get;private set;}
    public bool Xmas {get;private set;}
    public bool Nausea {get;private set;}
    public bool Slomo {get;private set;}
    public PcSecretBackdrop Backdrop {get;private set;}
    public int ImageRevision {get;private set;}
    public bool Apply(string text)
    {
        switch(text.Trim().ToUpperInvariant())
        {
            case "NORMAL":Reset();break;
            case "NOFRAME":NoFrame=!NoFrame;break;
            case "OLDSKOOL":Oldskool=!Oldskool;break;
            case "XMAS":Xmas=!Xmas;break;
            case "NAUSEA":Nausea=!Nausea;break;
            case "SLOMO":Slomo=!Slomo;break;
            case "STARFIELD":Backdrop=Backdrop==PcSecretBackdrop.Starfield?PcSecretBackdrop.Normal:PcSecretBackdrop.Starfield;break;
            case "NETWORK":Backdrop=Backdrop==PcSecretBackdrop.Network?PcSecretBackdrop.Normal:PcSecretBackdrop.Network;break;
            case "COLORSWAP":Add(PcImageCode.ColorSwap);break;
            case "BLACKANDWHITE":Add(PcImageCode.BlackAndWhite);break;
            case "GREENSCREEN":Add(PcImageCode.GreenScreen);break;
            case "AMBERSCREEN":Add(PcImageCode.AmberScreen);break;
            default:return false;
        }
        return true;
    }
    private void Add(PcImageCode code){imageCodes.Add(code);ImageRevision++;}
    public void Reset()
    {NoFrame=Oldskool=Xmas=Nausea=Slomo=false;Backdrop=PcSecretBackdrop.Normal;imageCodes.Clear();ImageRevision++;}

    // Input/output are straight ARGB. The renderer adapts premultiplied
    // textures at its boundary. Integer divisions deliberately stay separate.
    public uint Filter(uint argb,bool gem)
    {
        int r=(int)(argb>>16&255),g=(int)(argb>>8&255),b=(int)(argb&255);
        foreach(var code in imageCodes)
        {
            if(code==PcImageCode.ColorSwap){if(gem)(r,g,b)=(g,b,r);continue;}
            int gray=g*153/255+r*76/255+b*26/255;
            switch(code)
            {
                case PcImageCode.BlackAndWhite:r=g=b=gray;break;
                case PcImageCode.GreenScreen:r=0;g=gray|7;b=g*22/255;break;
                case PcImageCode.AmberScreen:r=gray|7;g=r*190/255;b=0;break;
            }
        }
        return (argb&0xff000000)|(uint)(r<<16|g<<8|b);
    }
}
