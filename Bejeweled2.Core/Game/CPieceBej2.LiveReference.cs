namespace Sexy;

public sealed partial class CPieceBej2
{
    // Names recovered using Bejeweled Live's leftover CPieceBej2 and checked
    // against original iOS accesses. Offsets remain the iOS object's layout.
    public float FallVelocity {get=>Float(0x1c);set=>Float(0x1c,value);}
    public int BombCountdown {get=>Int(0x58);set=>Int(0x58,value);}
    public int LastActiveTick {get=>Int(0x5c);set=>Int(0x5c,value);}
    public int ChangedTick {get=>Int(0x60);set=>Int(0x60,value);}
    public int LastGemType {get=>Int(0x64);set=>Int(0x64,value);}
    public bool Bombified {get=>Byte(0x70)!=0;set=>Byte(0x70,value?(byte)1:(byte)0);}
    public int BombifyTick {get=>Int(0x74);set=>Int(0x74,value);}
    public int ExplodeDelay {get=>Int(0x78);set=>Int(0x78,value);}
    public int SwapMultX {get=>Int(0x7c);set=>Int(0x7c,value);}
    public int SwapMultY {get=>Int(0x80);set=>Int(0x80,value);}
    public int SwapDirX {get=>Int(0x84);set=>Int(0x84,value);}
    public int SwapDirY {get=>Int(0x88);set=>Int(0x88,value);}
    public bool Shrinking {get=>Byte(0x9c)!=0;set=>Byte(0x9c,value?(byte)1:(byte)0);}
    public int ShrinkSize {get=>Int(0xa0);set=>Int(0xa0,value);}
    public int EffectNum {get=>Int(0xb8);set=>Int(0xb8,value);}
    public int EffectDelay {get=>Int(0xbc);set=>Int(0xbc,value);}
    public float EffectPercent {get=>Float(0xc0);set=>Float(0xc0,value);}
    public int SpinFrame {get=>Int(0xa4);set=>Int(0xa4,value);}
    public int SparkleLife {get=>Int(0xa8);set=>Int(0xa8,value);}
    public int SparkleFrame {get=>Int(0xac);set=>Int(0xac,value);}
    public bool ShineAnim {get=>Byte(0x8c)!=0;set=>Byte(0x8c,value?(byte)1:(byte)0);}
    public double ShineFactor {get=>Double(0x90);set=>Double(0x90,value);}
    public float ShineAnimFrame {get=>Float(0x98);set=>Float(0x98,value);}

    // Reused from Bejeweled Live's CPieceBej2.ContainsPoint overloads, with
    // iOS 0x000aaf4c checked: 40-pixel bounds and exactly nine sample points.
    // Retain sample order and strict upper bounds, including near-edge cases.
    public bool ContainsPoint(int x,int y)=>x>=X && y>=Y && x<X+40f && y<Y+40f;
    public bool ContainsPoint(int x,int y,int fuzzFactor)=>
        ContainsPoint(x,y) ||
        ContainsPoint(unchecked(x-fuzzFactor),unchecked(y-fuzzFactor)) ||
        ContainsPoint(x,unchecked(y-fuzzFactor)) ||
        ContainsPoint(unchecked(x+fuzzFactor),unchecked(y-fuzzFactor)) ||
        ContainsPoint(unchecked(x+fuzzFactor),y) ||
        ContainsPoint(unchecked(x+fuzzFactor),unchecked(y+fuzzFactor)) ||
        ContainsPoint(x,unchecked(y+fuzzFactor)) ||
        ContainsPoint(unchecked(x-fuzzFactor),unchecked(y+fuzzFactor)) ||
        ContainsPoint(unchecked(x-fuzzFactor),y);
}
