namespace Sexy;

public sealed class NativePhoenixPoint(double x,double y)
{public double X=x,Y=y;}
public sealed class NativePhoenixTrail(double x,double y,float angle,float length)
{
    public double X=x,Y=y,EndX=x,EndY=y;
    public float Angle=angle,Length=length,Width=(int)length>>2;
}
public sealed class NativePhoenixSmoke(double x,double y)
{public double X=x,Y=y;public float Alpha=1;public int Frame,Delay=5;}
public sealed class NativePhoenixRipple(double x,double y,float alpha,bool large)
{public double X=x,Y=y;public float Alpha=alpha,Scale;public bool Large=large;}

// Extension source: iOS 1.5.5 ARMv7 TriggerPrism 0x7120c,
// UpdatePhoenixExplosion 0x72c50, UpdateSmokeTrail 0x7f548 and
// UpdateRipple 0x7f648. This object owns the appended 1.5.5 fields;
// the original 1.5.2 board's native byte payload remains unchanged.
public sealed class NativePhoenixExplosion
{
    public bool Active;
    public int State,Clock,Step,Color,CenterX,CenterY;
    public List<NativePhoenixPoint> Points {get;}=[];
    public List<NativePhoenixTrail> Trails {get;}=[];
    public List<NativePhoenixSmoke> Smoke {get;}=[];
    public List<NativePhoenixRipple> Ripples {get;}=[];
    private static readonly NativePoint[] Directions=[new(-1,-1),new(1,-1),new(1,1),new(-1,1)]; // 0x27ed20
    // kamikaze_radians, recovered separately from the sprite/board state.
    public static readonly float[] Angles=[2.3561926f,.78539753f,-.78539753f,-2.3561926f]; // 0x27ed58

    public void Trigger(CBoardBej3State board,CPieceBej3State piece,bool ending,int color,
        NativeBlitzRareDrops drops,Func<int> rand,Action<string> sound)
    {
        sound("PHOENIX_FIREBALL");State=1;Clock=62;Active=true;Step=0;Color=color;
        Points.Clear();Trails.Clear();CenterX=unchecked(piece.Col*40);CenterY=unchecked(piece.Row*40);
        if(!ending){CenterX=unchecked(CenterX+20);CenterY=unchecked(CenterY+20);piece.ExplodeDelay=1;piece.Byte(0x164,1);}
        drops.PrismDelay=board.Byte(0x11d4)==0?rand()%400+400:0;
        foreach(var direction in Directions)
            Points.Add(new((double)(float)CenterX+((double)direction.X/1.414214015007019)*56.56850051879883*8d,
                (double)(float)CenterY+((double)direction.Y/1.414214015007019)*56.56850051879883*8d));
    }

    public void Update(CBoardBej3State board,NativePoint appSize,Action<string> sound,
        Action<CPieceBej3State,float,float> shards)
    {
        if(State==1)
        {
            for(int i=0;i<Points.Count;i++)
            {
                var point=Points[i];var direction=Directions[i];
                point.X=point.X+(double)((float)direction.X*-4.7140417f);
                point.Y=point.Y+(double)((float)direction.Y*-4.7140417f);
                if(Clock%10==0)Smoke.Add(new(point.X+-20d,point.Y+-20d));
            }
            if(Clock==10)sound("PHOENIX_IMPACT");
            if(Clock<1)
            {
                State=2;
                for(int i=0;i<4;i++)Trails.Add(new((double)(float)CenterX,(double)(float)CenterY,
                    Angles[i],(float)Math.Max(appSize.X,appSize.Y)/14f));
                Clock=0;Ripples.Add(new((double)(float)CenterX,(double)(float)CenterY,.5f,true));
            }
        }
        else
        {
            if(Clock<1)
            {
                Clock=12;
                for(int i=0;i<Trails.Count;i++)
                {
                    var direction=Directions[i];float distance=unchecked(Step*40);
                    float x=(int)(((float)CenterX+distance*(float)direction.X)+(float)direction.X*-10f);
                    float y=(int)(((float)CenterY+distance*(float)direction.Y)+(float)direction.Y*-10f);
                    foreach(var piece in board.Grid)
                    {
                        if(piece is null||piece.X>x||piece.Y>y||!(x<piece.X+40f)||!(y<piece.Y+40f))continue;
                        // 1.5.5 flags 7/8 map to 1.5.2 detonator/scramble 17/18.
                        if(!piece.IsFlagSet(17)&&!piece.IsFlagSet(18)&&!piece.IsFlagSet(11))
                        {piece.ExplodeDelay=1;shards(piece,x,y);}
                        break;
                    }
                    Ripples.Add(new((double)x,(double)y,1f,false));
                }
                Step=unchecked(Step+1);if(Step==8){Active=false;State=0;}
            }
            for(int i=0;i<Trails.Count;i++)
            {
                var direction=Directions[i];var point=Points[i];
                point.X=point.X+(double)((float)direction.X*4.7140417f);
                point.Y=point.Y+(double)((float)direction.Y*4.7140417f);
                Trails[i].EndX=point.X;Trails[i].EndY=point.Y;
            }
        }
        Clock=unchecked(Clock-1);
    }

    public void UpdateSmoke()
    {
        for(int i=0;i<Smoke.Count;)
        {
            var item=Smoke[i];item.Alpha=item.Alpha+-.048f;
            int delay=item.Delay;item.Delay=unchecked(delay-1);
            if(delay<1){item.Delay=5;int frame=item.Frame;item.Frame=unchecked(frame+1);if(frame>=20){Smoke.RemoveAt(i);continue;}}
            i++;
        }
    }
    public void UpdateRipples()
    {
        for(int i=0;i<Ripples.Count;)
        {
            var item=Ripples[i];item.Alpha=item.Alpha+(item.Large?-.004f:-.024f);
            if(item.Alpha>0f){item.Scale=item.Scale+(item.Large?.06f:.03f);i++;}
            else Ripples.RemoveAt(i);
        }
    }
}
