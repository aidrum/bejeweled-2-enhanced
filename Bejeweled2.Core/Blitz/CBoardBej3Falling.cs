namespace Sexy;

public sealed partial class CBoardBej3State
{
    // Complete normal UpdateFalling0x8c7ec. Collision carriers are local to
    // each column and update only for pieces actually visited by physics.
    public void UpdateFalling(Action<uint,int> playSample)
    {
        if(Byte(0x1158)!=0)
        {
            foreach(var p in Grid)if(p is not null)p.FallVelocity=0f;
            for(int col=0;col<8;col++)Float(0x2e0+col*4,0f);return;
        }
        int delay=Int(0xda4);
        if(delay>0)
        {
            delay=unchecked(delay-1);Int(0xda4,delay);
            if(delay==0)foreach(var p in Grid)if(p is not null&&p.FallVelocity!=0f)p.FallVelocity=.01f;
            return;
        }
        if(LightningStorms.Count!=0)return;
        int hitCount=0,hitX=0;
        for(int col=0;col<8;col++)
        {
            float belowY=1200f,belowVelocity=0f;
            for(int row=7;row>=0;row--)
            {
                var p=Grid[row*8+col];if(p is null)continue;
                bool blocked=HasActiveMotionSwap(p)||p.Matching;
                float velocity=p.FallVelocity;if(blocked&&!(velocity<0f))continue;
                float y=p.Y+velocity;p.Y=y;float target=row*40;
                if(y>=target)
                {
                    p.Y=target;
                    if(velocity>=.625f){hitCount=unchecked(hitCount+1);hitX=unchecked(hitX+SignedFloatWord(p.X)+20);}
                    if(velocity>0f)
                    {
                        if(Rare is {} rare&&p.IsFlagSet(11))rare.Sound("PHOENIX_GEM_DROP"); // 1.5.5 0x79b28.
                        p.FallVelocity=0f;Int(0x1564,1);
                    }
                }
                else
                {
                    float ceiling=belowY-40f;
                    if(y>=ceiling){p.Y=ceiling;p.FallVelocity=belowVelocity;}
                    else
                    {
                        double product=(CurveAt(0xdcc).GetOutVal()-1d)*.203125d;
                        float factor=(float)(1d+product),gravity=factor*.0859375f;
                        p.FallVelocity=velocity+gravity;Int(0x1558,2);
                    }
                }
                if(p.FallVelocity!=0f)p.LastActiveTick=Tick;
                belowY=p.Y;belowVelocity=p.FallVelocity;
            }
        }
        if(hitCount<1)return;
        int elapsed=unchecked(Int(0xcfc)-Tick);if(elapsed<0)elapsed=unchecked(-elapsed);
        if(elapsed<=7)return;
        Int(0xcfc,Tick);int x=hitX/hitCount;
        // Original Board::GetPanPosition0x10750, signed32 subtraction before
        // double conversion/division. Native pan units stay unnormalized.
        double displacement=(double)unchecked(x-160)/320d;
        int pan=SignedDoubleWord((displacement+displacement)*800d);playSample(0x2f63a8,pan);
    }

    private bool HasActiveMotionSwap(CPieceBej3State piece)
    {
        foreach(var s in Swaps)if(!s.IgnoreForFalling&&(ReferenceEquals(s.First,piece)||ReferenceEquals(s.Second,piece)))return true;
        return false;
    }

    // Complete IsGameIdle0x91420. A piece held by an active swap is allowed
    // even when its ordinary stillness predicate fails; an empty cell is not.
    public bool IsGameIdle()
    {
        if(Rare?.Phoenix.Active==true)return false;
        foreach(var p in Grid)
        {
            if(p is null)return false;
            if(!IsMoveCreditPieceStill(p)&&!HasActiveMotionSwap(p))return false;
        }
        if(Rare is not null&&NativeBlitzRareDrops.HasSet(this,null))return false;
        for(int direction=0;direction<2;direction++)for(int line=0;line<8;line++)
        {
            int previous=-1,count=0;
            for(int at=0;at<8;at++)
            {int color=Grid[direction==0?line*8+at:at*8+line]!.Color;count=color!=-1&&color==previous?count+1:1;if(count>2)return false;previous=color;}
        }
        return LightningStorms.Count==0&&Byte(0x1158)==0&&Int(0x1618)==0&&Byte(0x1159)==0;
    }
}
