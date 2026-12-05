namespace Sexy;

public static class NativeColorMath
{
    // ARMv7 0x00035e7c, original HSL bytes to packed ARGB. The Live reference
    // has a stub for this method; retain the target's integer divisions here.
    public static uint HslToArgb(int hue,int saturation,int luminosity)
    {
        double high=luminosity<128?luminosity*(saturation+255)/255:
            luminosity+saturation-saturation*luminosity/255;
        int low=(int)(luminosity*2-high);
        int sector=hue*6/256;
        double delta=(high-low)*((hue-sector*256/6)*6);
        int ascending=Math.Min((int)(low+delta/255.0),255);
        int descending=Math.Max((int)(high+delta/-255.0),0);
        int r,g,b;
        switch(sector)
        {
            case 1:r=descending;g=(int)high;b=low;break;
            case 2:r=low;g=(int)high;b=ascending;break;
            case 3:r=low;g=descending;b=(int)high;break;
            case 4:r=ascending;g=low;b=(int)high;break;
            case 5:r=(int)high;g=low;b=descending;break;
            default:r=(int)high;g=ascending;b=low;break;
        }
        return unchecked(0xff000000u|(uint)(r<<16)|(uint)(g<<8)|(uint)b);
    }
}
