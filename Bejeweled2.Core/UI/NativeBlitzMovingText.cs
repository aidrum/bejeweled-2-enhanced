namespace Sexy;

// iOS 1.5.5 EffectOverlay::DoMovingText 0x10768; mode2 branches of
// DoUpdate 0xfaf4 and Draw 0xeff4. Separate from the 1.5.2 announcement.
public sealed class NativeBlitzMovingText
{
    public bool Active;
    public int Width,Duration,Hold,Travel,TravelTick,TargetX,TargetY;
    public float Alpha,Spring,Rate,Distortion,Velocity,Settling;
    public void Start(int width,int duration,int hold,int travel,int targetX,int targetY)
    {
        Active=true;Width=Math.Min(width+16,375);Duration=duration;Hold=hold;Travel=travel;TravelTick=0;
        TargetX=targetX;TargetY=targetY;Alpha=0;Spring=.1f;Rate=1.4f/(float)duration;Distortion=1;Velocity=Settling=0;
    }
    public void Update(int pause,int dialogs)
    {
        if(!Active||pause>0||dialogs!=0)return;
        if(Duration<0)
        {
            if(Hold<0)
            {
                TravelTick=unchecked(TravelTick+1);Spring=(float)((double)Spring+-1.2d/(double)Travel);
                if(TravelTick>Travel){Active=false;return;}
                // Original ARM uses integer division here (0x0fcb8), even
                // though Alpha is float. Preserve its zero decrement at80.
                if(Travel<unchecked(TravelTick*2))Alpha=Alpha-(float)(1/(Travel/2));
            }
            else Hold=unchecked(Hold-1);
        }
        else
        {
            if(Settling<1f)Settling=Settling+.04f;
            float damping=Settling*.01f+.002f;
            float velocity=(Velocity-Distortion*damping)*(Settling*-.12f+.975f);
            Distortion=Distortion+velocity;Velocity=velocity;
            if(Math.Abs(Distortion)<.001f&&Math.Abs(velocity)<.0001f){Distortion=0;Velocity=0;}
            Spring=Math.Min(1.5f,Spring+Rate);Duration=unchecked(Duration-1);Alpha=Math.Min(1f,Alpha+.02f);
        }
    }
    public NativeAnnouncementDraw? Draw(CBoardBej3State board)
    {
        if(!Active||unchecked((uint)board.Int(0xb8))>1)return null;
        int x=board.Int(0x100)+board.Int(0x108)/2,y=board.Int(0x104)+board.Int(0x10c)/2;
        if(Duration<0&&Hold<1)
        {float pct=(float)TravelTick/(float)Travel;x=(int)((float)x+(float)unchecked(TargetX-x)*pct);y=(int)((float)y+(float)unchecked(TargetY-y)*pct);}
        float fit=board.Int(0x30)<board.Int(0x2c)?Spring*.8f:(float)((double)Spring*.67d);
        float width=((float)Width+Distortion*(float)Width*3.9f)*fit;
        float height=Math.Max(6f,(Distortion*46f*-1.8f+46f)*fit);
        return new(new(x-(int)(width*.5f),y-(int)(height*.5f),(int)width,(int)height),new(0,0,Width,46),
            (int)(Alpha*255f*board.Float(0x1b4)*board.Float(0x1b8)));
    }
}
