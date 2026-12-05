namespace Sexy;

public static partial class NativeHelpDrawing
{
    private static readonly uint[] BlitzHelpArt=[0x2f6114,0x2f6118,0x2f611c,0x2f6120];
    // Remaining original HelpScreen::Draw0x270dc panels4..12. Text literals
    // 0x259f88..0x25a958 and images are from this target, including its retired
    // Facebook/store explanations; displaying Help does not restore services.
    private static readonly string[] BlitzMessages=
    [
        "BEJEWELED BLITZ IS A FAST-PACED GAME.  SCORE AS MANY POINTS AS YOU CAN IN ONE MINUTE!",
        "LOG IN TO FACEBOOK TO COMPETE AGAINST YOUR FRIENDS IN WEEKLY TOURNAMENTS!",
        "MATCH MULTIPLIER GEMS TO INCREASE YOUR SCORE MULTIPLIER.",
        "MATCH COIN GEMS TO EARN COINS.",
        "BUY BOOSTS WITH COINS TO ENHANCE YOUR GAME!",
        "T AND L MATCHES WILL CREATE A STAR GEM.",
        "Buy Coins right from your iPhone/iPad/iPod Touch.  Access the Coin store to add more Coins.",
        "Our new Boost menu will help you keep track of your active Boosts. Auto-renew your 3 favorite Boosts by checking the Boost Auto-Renew checkbox in the Options menu.",
        "Check out the new Blitz backgrounds and art!"
    ];

    public static void Draw(int panel,int width,int height,int tick,float alpha,NativeHelpGrid grid,
        NativeHelpAnimation animation,double starFade,double starRotation,double starRotation2,bool landscape,NativeHelpDrawCalls c)
    {
        if(panel<4){DrawOrdinary(panel,width,height,tick,alpha,grid,animation,starFade,starRotation,starRotation2,c);return;}
        if(unchecked((uint)panel)>12)throw new ArgumentOutOfRangeException(nameof(panel));
        float[] v=animation.Values;int[] x=grid.Columns,y=grid.Rows;
        float brightness=(v[0]*255f)*alpha;
        var white=new NativeColor(255,255,255,unchecked((int)brightness));
        c.Fill(new(0,0,width,height),new(0,0,0,unchecked((int)(alpha*200f))));c.Title();
        if(panel==4)
        {
            Gem(x[0],y[0],2,v[5]);Swap(x[1],y[0],0,40,3,1,v[3]);Gem(x[2],y[0],2,v[5]);
            Gem(x[0],y[1],0,1);Swap(x[1],y[1],0,-40,2,v[5],v[2]);Gem(x[2],y[1],4,1);
            Arrow(x[1]+20,y[1],0x2f5ff8);
        }
        else if(panel==5)
        {
            uint logo=0x2f5ea0;Image(logo,(width-Cel(logo,0).Width)/2,y[0]-4,brightness);
        }
        else if(panel is 6 or 7)
        {
            int gx=x[1],gy=unchecked(y[1]-(int)(Math.Sin((double)v[4])*40.0));
            Gem(x[0],y[0],panel==6?2:0,v[5]);Swap(x[1],y[0],0,40,3,1,v[3]);Gem(x[2],y[0],2,v[5]);
            Gem(x[0],y[1],0,1);Gem(x[2],y[1],4,1);
            if(panel==6)
            {
                float a=brightness*v[5];Image(0x2f620c,gx-2,gy-2,a);Image(0x2f6268,gx+8,gy+8,a);
            }
            else
            {
                Image(0x2f61b8,gx-2,gy-2,brightness*v[5],0);
                uint coin=0x2f628c;
                if(!(v[4]<1.5708f))
                {
                    coin=0x2f61f8;
                    v[7]=Math.Max(v[7]-.015f,0);animation.CoinOffsetX=-5;
                    animation.CoinOffsetY-=1;
                    int frames=c.FrameCount!(coin);
                    y[3]=unchecked((int)(v[7]*(float)unchecked(frames*5)))%frames;
                }
                else {y[3]=0;animation.CoinOffsetX=0;animation.CoinOffsetY=0;}
                float cx=(float)gx-2f;cx+=20f;cx-=8f;cx+=animation.CoinOffsetX;
                float cy=(float)gy-2f;cy+=20f;cy-=8f;cy+=animation.CoinOffsetY;
                Image(coin,unchecked((int)cx),unchecked((int)cy),brightness*v[7],y[3]);
            }
            Image(0x2f623c,gx,gy,brightness*v[2]);Arrow(x[1]+20,y[1],0x2f5ff8);
        }
        else if(panel==8)
        {
            uint[] boosts=[0x2f615c,0x2f6144,0x2f6168,0x2f6138,0x2f6150];
            int bx=(width>>1)-((Cel(boosts[0],0).Width*5+40)>>1),by=y[0]+8;
            foreach(uint boost in boosts){Image(boost,bx,by,brightness);bx+=Cel(boost,0).Width+10;}
        }
        else if(panel==9)
        {
            int gx=unchecked(x[0]+(int)(Math.Sin((double)v[4])*40.0)),gy=y[0];
            Swap(gx,gy,0,0,2,1f-v[6],v[2]);Swap(x[1],y[0],-40,0,3,1,v[3]);
            Gem(x[2],y[0],2,v[5]);Gem(x[3],y[0],2,v[5]);
            Gem(x[0],y[1],0,1);Gem(x[1],y[1],2,v[5]);Gem(x[2],y[1],4,1);Gem(x[3],y[1],0,1);
            Gem(x[0],y[2],4,1);Gem(x[1],y[2],2,v[5]);Gem(x[2],y[2],0,1);Gem(x[3],y[2],4,1);
            // Star helper0x261dc uses tick/10 and excludes the last front cel.
            uint star=NativeAtlasImageIds.Global(0x2738+2),front=NativeAtlasImageIds.Global(0x273f);
            float a=((v[0]*alpha)*v[6])*255f;
            Image(star,gx-5,gy-5,a,(tick/10)%c.FrameCount!(star));
            Image(front,gx-20,gy-22,a,(tick/10)%(c.FrameCount!(front)-1));
            Arrow(x[1],y[0]+20,0x2f5ffc);
        }
        else if(panel==10)
        {
            uint add=0x2f60a4;Image(add,(width>>1)-(Cel(add,0).Width>>1),landscape?(y[1]+y[0])>>1:y[0],brightness);
        }
        else if(panel==12)
        {
            // Width stepping is based on the first image for all four, as ARM.
            uint[] art=BlitzHelpArt;
            int iw=Cel(art[0],0).Width,bx=(width>>1)-((iw*4+30)>>1),by=y[0]+8;
            foreach(uint image in art){Image(image,bx,by,brightness);bx+=iw+10;}
        }
        string text=panel==9&&landscape?"T AND L MATCHES WILL CREATE\nA STAR GEM.":BlitzMessages[panel-4];
        c.Text(grid.TextFrame,text,-1,0,white);

        NativeSourceRect Cel(uint image,int frame)=>c.ImageCel!(image,frame);
        void Image(uint image,int ix,int iy,float a,int frame=0)=>c.Image(new(image,ix,iy,Cel(image,frame),new(255,255,255,unchecked((int)a)),false));
        void Gem(int gx,int gy,int color,float size)
        {
            int shrink=unchecked((int)((1.0-(double)size)*7.0)),frame=unchecked(shrink-1);
            if(shrink==0)c.Image(new(Gems[color],gx,gy,new(0,0,40,40),white,false));
            else if(frame>=0&&frame<6)c.Image(new(Shrink[color],gx,gy,new(frame*40,0,40,40),white,false));
        }
        void Swap(int gx,int gy,int dx,int dy,int color,float size,float selector)
        {
            double sine=Math.Sin((double)v[4]);gx=unchecked(gx+(int)((double)dx*sine));gy=unchecked(gy+(int)(sine*(double)dy));
            Gem(gx,gy,color,size);Image(0x2f623c,gx,gy,brightness*selector);
        }
        void Arrow(int ax,int ay,uint image)
        {
            var size=Cel(image,0);Image(image,unchecked(ax-size.Width/2),unchecked(ay-size.Height/2),brightness*v[1]);
        }
    }
}
