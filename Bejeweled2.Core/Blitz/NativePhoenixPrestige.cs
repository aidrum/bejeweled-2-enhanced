namespace Sexy;

public sealed class NativePhoenixFeather
{
    public double X,Y;
    public float VelocityY=-1,Angle,Scale,Right,Left,VelocityX,Alpha;
    public bool Flipped,Chosen;
    public int Amount;
}
public sealed class NativePhoenixFire(double x,double y,int frame)
{public double X=x,Y=y;public float Alpha;public int Delay=10,Frame=frame;}
public sealed class NativePhoenixPrestigeProcess
{public float FireHeight=1,WinkDirection=1;}

// iOS 1.5.5 ARMv7 UpdatePhoenixPristige 0x7f768 (native spelling),
// CreateFire 0x71444, CreateFeathers 0x71760 and UpdateFeathers 0x6e38c.
// Offline uses CreateFeathers' built-in six-feather fallback: the original
// empty friend/payout catalog takes this branch, including its local MT roll.
public sealed class NativePhoenixPrestige
{
    public int State=7,Clock,WinkDelay,Coins,CoinsPerFlyout;
    public float Fade,Height,Rise,Wink;
    public bool Winner,BeakOpen,Visible;
    public double BeakX,BeakY;
    public List<NativePhoenixFeather> Feathers {get;}=[];
    public List<NativePhoenixFire> Fires {get;}=[];
    private static readonly int[] FeatherAmounts=[1000,5000,15000,25000,40000,100000]; // 0x27ed40

    public void Start(NativePhoenixExplosion explosion,Action<string> sound)
    {sound("PRISTIGE_FULL");Visible=true;State=0;Clock=200;Wink=0;explosion.Ripples.Add(new(160,160,.5f,true));}

    public void Update(CBoardBej3State board,MTRand local,Func<int> rand,Action<string> sound,
        NativePhoenixExplosion explosion,NativeBlitzRareDrops drops,NativePhoenixPrestigeProcess process,
        NativePoint appSize,Action<string,int> text)
    {
        switch(State)
        {
            case 0:
                if(board.Tick%50==0)explosion.Ripples.Add(new(160,160,.5f,true));
                Height=1;Fade=(float)Clock/-200f+1f;
                if(Clock<1){Clock=200;State=1;}
                break;
            case 1:
                if(Clock==199)text($"Burn Up Bonus 5,000 x{board.Int(0xd94)}",80);
                if(Clock<1)
                {
                    board.Score=unchecked(board.Score+board.Int(0xd94)*5000);Fires.Clear();BeakOpen=false;
                    CreateFeathers(board,local,rand);CreateFire(10,rand);State=2;sound("PHOENIX_BABY");
                }
                break;
            case 2:
                UpdateFeathers(board,sound,out int ready);
                int above=UpdateFires(rand);Height=Math.Max(0f,Height+-.005f);
                if((double)(process.FireHeight-Height)>=.05d){CreateFire(2,rand);process.FireHeight=Height;}
                if(ready==Feathers.Count||above==Fires.Count){process.FireHeight=1;Rise=0;State=3;}
                break;
            case 3:
                UpdateFeathers(board,sound,out _);UpdateFires(rand);Height=Math.Max(0f,Height+-.005f);Rise=Math.Min(1f,Rise+.005f);
                if(Rise>=1f)State=4;
                break;
            case 4:
                if(UpdateFeathers(board,sound,out _)){process.WinkDirection=1;WinkDelay=30;State=5;}
                break;
            case 5:
                UpdateFeathers(board,sound,out _);WinkDelay=unchecked(WinkDelay-1);
                if(WinkDelay<=0)
                {
                    Wink=Wink+process.WinkDirection*.05f;
                    if(Wink>=1.2f){sound("PHOENIX_WINK");Wink=1.2f;process.WinkDirection=-1;}
                    else if(Wink<0f)Wink=0;
                    if(Wink<=0f){Wink=0;State=Winner?6:7;if(!Winner)drops.PhoenixEnabled=false;Clock=300;}
                }
                break;
            case 6:
                UpdateFeathers(board,sound,out _);
                if(board.Int(0x158c)==0&&Coins>0)
                {
                    ReadOnlySpan<float> angles=[.6f,1.2f,1.8f,2.4f];
                    foreach(float angle in angles)
                    {
                        int index=Math.Abs((int)((double)(angle*4096f)/6.28318d)%4096);
                        float reach=-(float)Math.Max(appSize.X,appSize.Y);
                        bool portrait=appSize.X<=appSize.Y;
                        int y=(int)((portrait?375f:220f)+NativeBoardTrig.Sin(index)*reach);
                        int x=(int)((portrait?150f:-81f)+NativeBoardTrig.Cos(index)*reach);
                        var animation=new CEffectState(8);animation.Int(4,unchecked((int)((uint)(ushort)y|((uint)(ushort)x<<16))));
                        board.CoinAnimations.Add(animation);Coins=unchecked(Coins-CoinsPerFlyout);
                    }
                    board.Int(0x158c,10);board.Int(0x1594,0);board.Byte(0x1598,1);
                }
                if(Clock<1){State=7;drops.PhoenixEnabled=false;}
                break;
        }
        Clock=unchecked(Clock-1);
    }

    private int UpdateFires(Func<int> rand)
    {
        int above=0;
        foreach(var fire in Fires)
        {
            fire.Y=fire.Y+-1.649999976158142d;fire.Alpha=(float)(rand()%25)/100f+.55f;
            int old=fire.Delay;fire.Delay=unchecked(old-1);
            if(old<1){fire.Delay=10;fire.Frame=fire.Frame>3?0:unchecked(fire.Frame+1);}
            if(fire.Y< -91d)above++;
        }
        return above;
    }
    public void CreateFire(int count,Func<int> rand)
    {
        for(int i=0;i<count;i++)
        {
            float x,y;
            if(Fires.Count==0){x=160-(57>>1);y=((160f+(382>>1))-(1f-Height)*382f)-91f;}
            else if((i&1)!=0){x=(float)(Fires[0].X-(double)(float)(57>>2));y=(float)(Fires[0].Y-(double)(float)(57>>4));}
            else {x=(float)(Fires[^1].X+(double)(float)(57>>2));y=(float)(Fires[^1].Y-(double)(float)(57>>4));}
            var fire=new NativePhoenixFire((double)x,(double)y,rand()%5);
            // 0x716fc hooks odd records before the sentinel (append);
            // 0x71734 hooks even records before the current first node.
            if((i&1)!=0)Fires.Add(fire);else Fires.Insert(0,fire);
        }
    }
    public void CreateFeathers(CBoardBej3State board,MTRand local,Func<int> rand)
    {
        Feathers.Clear();Winner=false;uint selected=local.Next()%6;
        for(int i=0;i<6;i++)
        {
            var feather=new NativePhoenixFeather{Amount=FeatherAmounts[i],Chosen=selected==(uint)i};
            int width=board.Int(0x2c),height=160-(382>>4);
            if(feather.Chosen)
            {
                Winner=i==5;feather.Flipped=true;feather.Y=height;
                feather.X=(double)(160f-(float)((int)(151f*1.2f)>>2));feather.VelocityX=-.6f;feather.Scale=1.2f;
                feather.Right=(float)(feather.X+(double)(width>>2));feather.Left=(float)(feather.X-(double)(width>>2));
                Coins=feather.Amount;CoinsPerFlyout=feather.Amount/20;
            }
            else
            {
                feather.Flipped=(i&1)==0;
                feather.Y=height;feather.X=(double)((float)(rand()%(width-(width>>3&~1)))+(float)(width>>4));
                feather.VelocityX=(rand()&1)==0?.6f:-.6f;feather.Scale=(float)(rand()%4)/20f+.6f;
                feather.Right=(float)(feather.X+(double)(float)(rand()%(width>>3))+(double)(width>>2));
                feather.Left=(float)((feather.X-(double)(float)(rand()%(width>>3)))-(double)(width>>2));
            }
            Feathers.Add(feather);
        }
    }
    public bool UpdateFeathers(CBoardBej3State board,Action<string> sound,out int ready)
    {
        ready=0;bool caught=false;
        foreach(var feather in Feathers)
        {
            feather.Y=feather.Y+(double)feather.VelocityY;
            // Ghidra incorrectly renders the ARM BLT at 0x6e458 as NAN.
            // Assembly tests velocityY<0, the rising half of the trajectory.
            if(feather.VelocityY<0f)
            {
                feather.Alpha=(float)Math.Min((double)feather.Alpha+.005d,1d);
                feather.Angle=feather.Angle+(feather.Flipped?.004f:-.004f);
                if(feather.Y<-(double)(float)(board.Int(0x30)>>2))
                {
                    feather.Alpha=1;feather.VelocityY=-feather.VelocityY;feather.Angle=0;
                    if(feather.Chosen){feather.X=BeakX;feather.Y=-100d;}ready++;
                }
            }
            else
            {
                feather.X=feather.X+(double)feather.VelocityX;
                if(feather.VelocityX!=0f)feather.Angle=feather.Angle+(feather.VelocityX>0f?.0045f:-.0045f);
                if(feather.X>=(double)feather.Right||feather.X<=(double)feather.Left)feather.VelocityX=-feather.VelocityX;
                if(!feather.Chosen)feather.Alpha=Math.Max(0f,feather.Alpha+-.003f);
                else
                {
                    double dx=BeakX-feather.X,dy=BeakY-feather.Y;if(dx*dx+dy*dy<=6400d)BeakOpen=true;
                    int distance=(int)((double)(int)feather.Y-BeakY);
                    if(Math.Abs(distance)<=22||(double)(int)feather.Y>BeakY||feather.VelocityY==0f)
                    {
                        if(feather.VelocityY!=0f)sound("PHOENIX_CATCH");caught=true;BeakOpen=false;
                        feather.VelocityY=feather.VelocityX=feather.Angle=0;
                    }
                }
                if(feather.Y>(double)((float)board.Int(0x30)+(float)(board.Int(0x30)>>3)))ready++;
            }
        }
        return caught;
    }
}
