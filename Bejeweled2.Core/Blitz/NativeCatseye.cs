namespace Sexy;

public sealed class NativeCatLaser
{
    public bool Active=true; //1.5.5 CatLaser+0, record size0x38.
    public float TargetX,TargetY,X=188,Y=180,Dx,Dy,Speed,Angle,Grow=.1f;
    public NativeColor Color=new(255,255,255,255);
}

// Function-static state in UpdateCatsEye0x80e80, retained between rounds.
public sealed class NativeCatseyeProcess
{
    public bool RightToLeft;
    public double MiniDx,MiniDy;
    public int TargetX,TargetY,TargetWidth,TargetHeight;
    public float EyeStep=.03f,RetractionStep=.1f,FinalWobbleStep;
    //0x81f64 reads the automatic CatLaser.grow slot before0x81fa0 writes
    //0.1. Native first-use stack contents are unspecified. Normalize that
    //one-frame placement to zero, then retain the assigned scratch value.
    public float BeamGrowScratch;
}

public sealed record NativeCatseyeCalls(Func<int> Rand,Action<string> Sound,
    Action<CPieceBej3State,int,int> Explode,Func<int,BlitzEffectData> CreateEffect,
    Action<BlitzEffectData> AddEffect,NativePoint AppSize);

// iOS1.5.5 ARMv7 UpdateCatsEye0x80e80. Field names are inferred from the
// actual update/draw pair; source offsets below refer exclusively to1.5.5.
// Board/owned-piece operations are explicit services of the existing port.
public sealed class NativeCatseye
{
    public bool Active; //+15d4
    public int Delay,State,Tick,StartTick,ShotTick; //+15d8..15e8
    public float MainScale=.01f,MainAngle,EyeScale=.01f,EyeAngle,WobbleAngle,Pulse,WobbleX,WobbleY,Radius,OrbitAngle,MiniScale=1;
    public int ParticleClock=10,RayClock=10,RayIndex,RayBits;
    public double MiniX=-1000,MiniY=-1000,MiniTargetX=-1000,MiniTargetY=-1000;
    public List<NativeCatLaser> Lasers {get;}=[]; //+164c/+1650/+1654

    public void Start(){Active=true;Delay=120;} // GameOver0x77ab0,0x77d90.

    public void Update(CBoardBej3State board,bool phoenixActive,NativeCatseyeProcess process,NativeCatseyeCalls c)
    {
        //0x80ee0..0x80f44. Updates stop while another effect owns the board.
        if(board.LightningStorms.Count!=0||board.Int(0xd84)!=0||phoenixActive||board.Byte(0x1158)!=0||board.Int(0x1618)>0||board.Byte(0x1159)!=0)return;
        float limit=Math.Max(c.AppSize.X/2,c.AppSize.Y/2)+(c.AppSize.Y/2<c.AppSize.X/2?174:177);
        foreach(var laser in Lasers)
        {
            if(!laser.Active)continue;
            laser.Color=laser.Color.G==0?new(255,255,255,255):new(255,0,0,255);
            if(laser.Grow<1f)
            {
                laser.Grow=Math.Min(laser.Grow+.1f,1f);
                laser.X=188f+(laser.Dx*37.5f)*laser.Grow;
                laser.Y=180f+(laser.Dy*37.5f)*laser.Grow;
            }
            else {laser.X=laser.X+laser.Dx*laser.Speed;laser.Y=laser.Y+laser.Dy*laser.Speed;}
            int x=(int)laser.X,y=(int)laser.Y,tx=(int)laser.TargetX,ty=(int)laser.TargetY;
            if(x<tx-40||x>=tx+40||y<ty-40||y>=ty+40)continue;
            // Native scans row-major for the gem containing the TARGET,
            // rather than whichever gem the traveling beam currently covers.
            foreach(var piece in board.Grid)
            {
                if(piece is null||tx<piece.X||ty<piece.Y||!(tx<piece.X+40f)||!(ty<piece.Y+40f))continue;
                c.Sound("LC_LASEREXPLODE");c.Explode(piece,(int)piece.CX(),(int)piece.CY());laser.Active=false;break;
            }
        }
        if(State is 4 or 5)UpdateMini(process,c,limit);
        switch(State)
        {
            case 0:
                c.Sound("LC_SPININTRO");
                if(RayClock==0)
                {RayClock=10;if(RayIndex==6)State=1;else{RayBits|=1<<(RayIndex&255);RayIndex=unchecked(RayIndex+1);}}
                RayClock=unchecked(RayClock-1);break;
            case 1:
                if(RayClock==0)
                {RayClock=10;if(RayIndex>=0){RayBits^=1<<((6-RayIndex)&255);RayIndex=unchecked(RayIndex-1);}}
                RayClock=unchecked(RayClock-1);
                if(MainScale<1.4f)MainScale=Math.Min(MainScale+.026666667f,1.4f);
                else if(RayIndex==0){StartTick=Tick;State=2;c.Sound("LC_SPINUP");}
                break;
            case 2:
                if(unchecked(Tick-StartTick)<75)
                {EyeScale=Math.Min(EyeScale+.013333334f,1f);EyeAngle=EyeAngle+.16755161f;ShotTick=Tick;}
                else {OrbitAngle=0;EyeAngle=0;Radius=0;State=3;c.Sound("LC_4CATSOUT");}
                break;
            case 3:
                OrbitAngle=OrbitAngle+.1f;
                if(Radius>=limit){OrbitAngle=0;Radius=limit;State=5;}
                else Radius=Radius+3f;
                break;
            case 4:
                WobbleAngle=WobbleAngle+.05f;WobbleY=CosAngle(WobbleAngle)*5f;
                int elapsed=unchecked(Tick-ShotTick);
                if(elapsed>29)
                {State=5;if(Lasers.Count==14)process.FinalWobbleStep=-(int)WobbleY/20f;ShotTick=Tick;}
                else if(elapsed==1)
                {
                    ReadOnlySpan<NativePoint> target=[new(1,1),new(1,6),new(6,1),new(6,6)];
                    var point=target[Lasers.Count&3];float first=point.X*40+20,second=point.Y*40+20;
                    float dx=second-188f,dy=first-180f,len=MathF.Sqrt(dy*dy+dx*dx);
                    var laser=new NativeCatLaser{TargetX=second,TargetY=first,Dx=dx/len,Dy=dy/len,Speed=len/25f};
                    laser.Angle=(float)(Math.Acos(-laser.Dy)*((Lasers.Count&1)!=0?-1d:1d));
                    laser.X=188f+(laser.Dx*37.5f)*process.BeamGrowScratch;laser.Y=180f+(laser.Dy*37.5f)*process.BeamGrowScratch;
                    process.BeamGrowScratch=.1f;
                    Lasers.Add(laser);c.Sound("LC_LASERSHOT");
                }
                break;
            case 5:
                if(Lasers.Count==14)
                {
                    if(unchecked(Tick-ShotTick)>19&&MiniTargetX==-1000d&&MiniTargetY==-1000d)
                    {State=6;c.Sound("LC_4CATSIN");}
                    WobbleY=WobbleY+process.FinalWobbleStep;
                }
                else
                {
                    if(unchecked(Tick-ShotTick)>19){ShotTick=Tick;State=4;}
                    WobbleAngle=WobbleAngle+.05f;WobbleY=CosAngle(WobbleAngle)*5f;
                }
                break;
            case 6:
                OrbitAngle=OrbitAngle+.1f;
                if(Radius<=0f){Radius=0;State=7;c.Sound("LC_SPINDOWN");}
                else Radius=Radius-3f;
                break;
            case 7:case 8:
                if(EyeScale>0f)
                {
                    EyeScale=EyeScale+-.013333334f;
                    if(EyeScale<0f)EyeScale=0f;
                    else if(EyeScale>=.5f)break;
                    process.RetractionStep=.1f;State=8;
                }
                if(State==8)
                {
                    if(MainScale>0f){MainScale=Math.Max(MainScale+-.026666667f,0f);Pulse=.0001f;}
                    else if(Pulse<=0f){State=9;Active=false;}
                    else {Pulse=Pulse+process.RetractionStep;if(Pulse>2f){Pulse=2f;process.RetractionStep=-process.RetractionStep;}}
                }
                break;
        }
        if(State is 7 or 8)EyeAngle=EyeAngle+-.16755161f;
        MainAngle=MainAngle+-.16755161f;Tick=unchecked(Tick+1);
    }

    private void UpdateMini(NativeCatseyeProcess p,NativeCatseyeCalls c,float limit)
    {
        ParticleClock=unchecked(ParticleClock-1);
        if(MiniTargetX==-1000d&&(MiniTargetY!=-1000d||Lasers.Count==14))MoveMini();
        else if(MiniTargetX==-1000d)
        {
            MiniScale=0;
            float first=160f-c.Rand()%320,second=160f-c.Rand()%320;
            double targetX,targetY;
            if(!p.RightToLeft){MiniX=-174;MiniY=first+160f;targetX=limit;targetY=second+160f;}
            else {MiniX=limit;MiniY=first+160f;targetX=-174;targetY=second+160f;}
            p.MiniDx=targetX-MiniX;p.MiniDy=targetY-MiniY;p.RightToLeft=!p.RightToLeft;
            double length=(double)(float)Math.Sqrt(p.MiniDx*p.MiniDx+p.MiniDy*p.MiniDy);
            p.MiniDx=p.MiniDx/length;p.MiniDy=p.MiniDy/length;
            MiniTargetX=targetX;MiniTargetY=targetY;p.TargetX=(int)(targetX-8);p.TargetY=(int)(targetY-8);p.TargetWidth=p.TargetHeight=16;
            c.Sound("LC_MINICAT_0"+(c.Rand()%3+1));
        }
        else MoveMini();
        Pulse=Pulse+p.EyeStep;
        if(Pulse>1f){Pulse=1f;p.EyeStep=-p.EyeStep;}
        else if(Pulse<0f){Pulse=0;p.EyeStep=-p.EyeStep;}

        void MoveMini()
        {
            MiniX=MiniX+p.MiniDx*8d;MiniY=MiniY+p.MiniDy*8d;MiniScale=MiniScale+.01f;
            if(ParticleClock<1)
            {
                ParticleClock=10;float credit=0;
                for(int i=0;i<40;i++)
                {
                    credit=credit+.25f;if(credit<1f)continue;
                    var effect=c.CreateEffect(0);credit=credit+-1f;
                    double angle=((double)i*.503+(double)(c.Rand()%100)/800d)*4096d/6.28318;
                    int index=Math.Abs((int)angle%4096),radius=(int)((double)i*.5);
                    effect.Storage.Float(8,(float)(MiniX+(double)(int)((float)radius*NativeBoardTrig.Cos(index))));
                    effect.Storage.Float(12,(float)(MiniY+(double)(int)((float)radius*NativeBoardTrig.Sin(index))));
                    effect.Storage.Float(0x38,(float)(radius/10));c.AddEffect(effect);
                }
            }
            if((int)MiniX>=p.TargetX&&(int)MiniX<p.TargetX+p.TargetWidth&&(int)MiniY>=p.TargetY&&(int)MiniY<p.TargetY+p.TargetHeight)
            {MiniTargetX=MiniTargetY=-1000d;}
        }
    }
    private static float CosAngle(float angle)
    {float scaled=angle*4096f;int index=Math.Abs((int)((double)scaled/6.28318)%4096);return NativeBoardTrig.Cos(index);}
}
