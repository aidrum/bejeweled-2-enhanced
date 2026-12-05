namespace Sexy;

public sealed partial class CBoardBej3State
{
    // Per-piece portion of0xa4668. Native0xab314 Shake and0xab2c4 fall
    // are included;0xab2c0 StampOverlay is an actual empty function.
    private void UpdateGamePieces(MTRand global,BlitzUpdateGameCalls calls)
    {
        bool explosion=false,allSettled=true;CPieceBej3State? lastScramble=null;
        if(Rare is {} beforePieces)beforePieces.Drops.PhoenixPresent=false;
        for(int row=0;row<8;row++)for(int col=0;col<8;col++)
        {
            CPieceBej3State? p=Grid[row*8+col];if(p is null)continue;
            int state=Int(0x1558);
            if(state==4)
            {
                p.Int(0x18,unchecked((int)(BlitzPointData.RandomFloat(global)*5f)));
                p.Int(0x1c,unchecked((int)(BlitzPointData.RandomFloat(global)*5f)));continue;
            }
            if(state==5)
            {
                p.Float(0x544,p.Float(0x544)+p.Float(0x70));p.Float(0x548,p.Float(0x548)+p.FallVelocity);
                float velocity=p.FallVelocity+.046875f;p.FallVelocity=velocity+.01171875f;continue;
            }
            UpdateGameImmunity(p);
            if(p.Float(0x23c)==0f)
            {
                if(p.Byte(0x4c)!=0)
                {
                    double shine=p.Double(0x50)-.012;p.Double(0x50,shine);
                    if(shine<0d){p.Byte(0x4c,0);calls.MarkDirty();}
                }
                if(ReferenceEquals(p,SelectedPiece))
                {
                    double shine=p.Double(0x50)+.045;p.Double(0x50,shine);if(shine>1d)p.Double(0x50,1d);
                    if(p.Byte(0x4c)==0){p.Byte(0x4c,1);p.Int(0x58,0);}
                }
                if(p.Byte(0x4c)!=0)
                {float frame=p.Float(0x58)+.0625f;p.Float(0x58,frame);if(!(frame<10f))p.Float(0x58,frame-10f);calls.MarkDirty();}
            }
            else
            {
                UpdateGameSpin(p);
                if(p.IsFlagSet(13))
                {
                    if(p.Int(0x238)>19){p.Int(0x238,0);p.Int(0x23c,0);}
                    if(p.Float(0x23c)!=0f&&p.Int(0x238)>4&&p.Int(0x238)<11)
                    {p.Counter=unchecked(p.Counter-1);p.Int(0x238,16);} //Actual StampOverlay0xab2c0 returns.
                }
            }
            if(p.Int(0x5c)>0)
            {
                int life=unchecked(p.Int(0x5c)-1);p.Int(0x5c,life);
                if(life%5==0){p.Int(0x60,unchecked(p.Int(0x60)+1));calls.MarkDirty();}
            }
            if(p.ExplodeDelay>0)
            {
                p.ExplodeDelay=unchecked(p.ExplodeDelay-1);
                if(p.ExplodeDelay==0)
                {
                    if(p.IsFlagSet(20))
                    {
                        int immunity=p.Int(0x16c);p.Int(0x16c,1);calls.Explode(SignedFloatWord(p.CX()),SignedFloatWord(p.CY()));
                        p.Int(0x16c,immunity);p.ClearFlag(20);explosion=true;
                    }
                    else if(p.IsFlagSet(1)&&p.IsFlagSet(3))LightningStorms.Add(calls.CreateLightningStorm(p));
                    else if(p.IsFlagSet(1)||(p.IsFlagSet(3)&&p.Int(0x16c)>0))
                    {
                        calls.AddPoints(new(SignedFloatWord(p.CX()),SignedFloatWord(p.CY()),20,calls.White,p.Int(0x178),1,1,p.MoveCreditId));
                        calls.Explode(SignedFloatWord(p.CX()),SignedFloatWord(p.CY()));calls.DeletePiece(ref p);explosion=true;
                    }
                    else
                    {
                        bool special=p.IsFlagSet(2)||p.IsFlagSet(3)||p.IsFlagSet(16)||p.IsFlagSet(6)||Rare is not null&&p.IsFlagSet(11);
                        if(!special||!calls.TriggerSpecial(p))
                        {
                            if(p.IsFlagSet(17)||p.IsFlagSet(18))
                                calls.AddPoints(new(SignedFloatWord(p.CX()),SignedFloatWord(p.CY()),300,calls.White,p.Int(0x178),1,1,p.MoveCreditId));
                            calls.SmallExplode(p,p.CX(),p.CY(),1,0);explosion=true;
                        }
                    }
                }
            }
            if(p is not null)
            {
                if(p.Matching&&Tick%3==0)p.Int(0x24,unchecked(p.Int(0x24)+1));
                if(p.Int(0x24)>5)calls.DeletePiece(ref p);
                if(p is not null)
                {
                    if(p.Int(0x238)!=0||ReferenceEquals(p,SelectedPiece))
                    {
                        int frames=calls.GemImageFrameCount(unchecked(10026+p.Color));
                        if(Tick%3==0)p.Int(0x238,unchecked(p.Int(0x238)+1)%frames);calls.MarkDirty();
                    }
                    p.CurveAt(0xec).IncInVal();
                    float rotation=p.Float(0x158);
                    if(rotation!=0f||p.Byte(0x210)!=0)
                    {float next=rotation+.02f;p.Float(0x158,next);if(!(next<1f))p.Int(0x158,0);}
                    if(p.DestPct.GetOutVal()!=0d)
                    {
                        p.DestPct.IncInVal();int fromCol=p.Col,toCol=p.Int(0x1e8);
                        double first=p.DestPct.GetOutVal(),second=p.DestPct.GetOutVal();
                        p.X=(float)((double)unchecked(toCol*40)*second+(double)unchecked(fromCol*40)*(1d-first));
                        int fromRow=p.Row,toRow=p.Int(0x1ec);first=p.DestPct.GetOutVal();second=p.DestPct.GetOutVal();
                        p.Y=(float)((double)unchecked(toRow*40)*second+(double)unchecked(fromRow*40)*(1d-first));
                        if(Byte(0x1620)!=0)allSettled=false;
                    }
                }
            }
            if(p is not null&&p.IsFlagSet(18))lastScramble=p;
            if(p is not null&&p.IsFlagSet(11)&&Rare is {} rare)
            {
                if(!rare.Drops.PhoenixPieces.TryGetValue(p.Id,out var animation))
                    rare.Drops.PhoenixPieces.Add(p.Id,animation=new());
                animation.Update(Tick);rare.Drops.PhoenixPresent=true;
            }
        }
        if(allSettled&&Byte(0x1620)!=0)
        {Byte(0x1620,0);Int(0x1564,1);if(lastScramble is not null&&Int(0x161c)==0)calls.DeletePiece(ref lastScramble);}
        if(explosion)calls.PlaySample(0x2f634c);
    }
}
