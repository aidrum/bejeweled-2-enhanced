namespace Sexy;

public sealed partial class CBoardBej3State
{
    public bool TriggerSpecial(CPieceBej3State piece,CPieceBej3State? source,MTRand local,NativePoint appSize)=>
        TriggerSpecial(piece,source,local,(p,type)=>CreateLightningStorm(p,type,appSize));

    // Complete TriggerSpecial0x96c78. Native has no explicit color override
    // or Live's achievements/stat/orientation side effects.
    public bool TriggerSpecial(CPieceBej3State piece,CPieceBej3State? source,MTRand local,
        Func<CPieceBej3State,int,CEffectState> createStorm)
    {
        if(piece.Byte(0x164)!=0)return false;
        if(piece.IsFlagSet(1)){piece.ExplodeDelay=1;return true;}
        if(piece.IsFlagSet(2)&&!HasStormFor(piece.Id))
        {
            int color;
            if(source is null){color=piece.Int(0x1fc);if(color==-1)color=(int)(local.Next()%7u);}
            else {color=source.Color;if(color==-1)color=source.Int(0x1fc);}
            DoHypergem(piece,color,createStorm);return true;
        }
        if(piece.IsFlagSet(3)&&!HasStormFor(piece.Id))
        {piece.Byte(0x164,1);LightningStorms.Add(createStorm(piece,2));return true;}
        if(piece.IsFlagSet(6)){piece.Byte(0x164,1);piece.ExplodeDelay=1;return true;}
        if(piece.IsFlagSet(11)&&Rare is {} rare)rare.TriggerPrism!(piece,false,-1); // 1.5.5 0x747e4; returns false
        return false;
    }
    private bool HasStormFor(int id)
    {foreach(var storm in LightningStorms)if(storm.Int(0x34)==id)return true;return false;}
}
