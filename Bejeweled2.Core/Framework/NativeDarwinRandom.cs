// Derived from Apple Libc-594.9.5 stdlib/random-fbsd.c (BSD license).
// Copyright (c) 1983, 1993 The Regents of the University of California.
// This product includes software developed by the University of California,
// Berkeley and its contributors. Full terms: licenses/darwin-random.txt.
namespace Sexy;

// Platform libc service imported at ARMv7 random0x256268/srandom0x2563a0.
// Published Apple default TYPE_3:31 uint32 words, separation3, strong seeding.
// This is separate from the game's local and process-wide Mersenne Twisters.
public sealed class NativeDarwinRandom
{
    private readonly uint[] state=
    [
        0x991539b1,0x16a5bce3,0x6774a4cd,0x3e01511e,0x4e508aaa,0x61048c05,
        0xf5500617,0x846b7115,0x6a19892c,0x896a97af,0xdb48f936,0x14898454,
        0x37ffd106,0xb58bff9c,0x59e17104,0xcf918a49,0x09378c83,0x52c7a471,
        0x8d293ea9,0x1f4fc301,0xc3db71be,0x39b44e1c,0xf8a44ef9,0x4c8b80b1,
        0x19edc328,0x87bf4bdd,0xc9b240e5,0xe9ee4b1b,0x4382aee7,0x535b6b41,
        0xf3bec5da
    ];
    public int FrontIndex {get;private set;}=3;
    public int RearIndex {get;private set;}
    public uint[] ExportWords()=>(uint[])state.Clone();

    public void Seed(uint seed)
    {
        state[0]=seed;
        for(int i=1;i<31;i++)state[i]=GoodRand(unchecked((int)state[i-1]));
        FrontIndex=3;RearIndex=0;
        for(int i=0;i<310;i++)Next();
    }
    private static uint GoodRand(int value)
    {
        // The Apple source deliberately preserves signed32 division/remainder
        // for seed words with bit31 set. Zero is replaced only inside good_rand.
        if(value==0)value=123459876;
        int next=unchecked(16807*(value%127773)-2836*(value/127773));
        if(next<0)next=unchecked(next+0x7fffffff);
        return unchecked((uint)next);
    }
    public int Next()
    {
        uint sum=unchecked(state[FrontIndex]+state[RearIndex]);state[FrontIndex]=sum;
        if(++FrontIndex>=31){FrontIndex=0;RearIndex++;}
        else if(++RearIndex>=31)RearIndex=0;
        return (int)(sum>>1);
    }
}
