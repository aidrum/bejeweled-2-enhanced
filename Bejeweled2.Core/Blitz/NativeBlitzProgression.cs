namespace Sexy;

// FacebookImpl LevelForXP0xb9010 / XPForLevel0xb909c. The native64-bit
// accumulation increases each level's requirement by250,000 (literal0xb9098).
public static class NativeBlitzProgression
{
    public static float LevelForXp(ulong xp)
    {
        ulong level=0,total=0,next=250000;
        while(true)
        {
            total=unchecked(total+next);next=unchecked(next+250000);
            if(xp<total)return level;
            level=unchecked(level+1);
        }
    }
    public static ulong XpForLevel(int level)
    {
        ulong total=0,next=250000;
        for(int i=0;i<level;i++){total=unchecked(total+next);next=unchecked(next+250000);}
        return total;
    }
}
