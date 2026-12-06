using Microsoft.Xna.Framework;

namespace Sexy;

// Graphics boundary of the 1.5.5 draw routines. Logical coordinates/cels
// stay at the original iPhone resolution, using the separate Rare Gem atlas.
internal static class BlitzRareRenderer
{
    private static float trailPulse=1,trailDirection=1; // Native data 0x2b348c/0x2b3488.
    private static readonly NativeColor[] PrismColors=[new(255,255,0),new(255,255,255),new(0,128,255),new(255,0,0),new(255,0,255),new(255,128,0),new(0,255,0)]; // 0x9084c -> 0x2d131c.
    private static NativeColor PrismColor(int index)=>PrismColors[index is >=0 and <7?index:0];
    private static Image Rare(string name)=>BlitzRareResources.Image(name);
    private static void Tint(Graphics g,float opacity,int r=255,int green=255,int b=255)
    {g.SetColorizeImages(true);g.SetColor(new Color(r,green,b,(int)Math.Clamp(opacity*255f,0f,255f)));}
    private static void Sprite(Graphics g,Image image,float x,float y,float sx=1,float sy=1,float angle=0,int frame=0,TRect? source=null)
    {
        float cos=MathF.Cos(angle),sin=MathF.Sin(angle);
        var matrix=new SexyMatrix3{m00=cos*sx,m01=sin*sy,m10=-sin*sx,m11=cos*sy,m22=1};
        g.DrawImageMatrix(image,matrix,source??image.GetCelRect(frame),x,y);
    }
    public static void DrawPiece(Graphics g,CBoardBej3State board,CPieceBej3State piece,float opacity)
    {
        var rare=board.Rare!;
        if(!rare.Drops.PhoenixPieces.TryGetValue(piece.Id,out var animation))animation=new();
        float x=piece.X+piece.Int(0x18),y=piece.Y+piece.Int(0x1c),crossfade=animation.Crossfade;
        g.PushState();g.SetDrawMode(0);Tint(g,1);g.DrawImage(Rare("PRISM_GLOW"),(int)(x-5f),(int)(y-5f));
        Tint(g,(1f-crossfade)*opacity);g.DrawImageCel(BlitzGemArtwork.Image(0x2f6190),(int)x,(int)y,0);
        Tint(g,crossfade*.75f*opacity);g.DrawImageCel(BlitzGemArtwork.Image(NativeAtlasImageIds.Global(0x272a+animation.ColorFrame)),(int)x,(int)y,0);
        Tint(g,(1f-crossfade)*.5f*opacity);g.DrawImageCel(BlitzGemArtwork.Image(0x2f61cc),(int)x,(int)y,0);
        Tint(g,opacity,255,255,0);g.SetDrawMode(1);
        Sprite(g,Res.IMAGE_STAR_FRONT,x+piece.Float(0x544)+20f,y+piece.Float(0x548)+20f,1,1,.785395f,animation.EffectFrame);
        g.PopState();
    }
    public static void DrawBoard(Graphics g,CBoardBej3State board)
    {
        if(board.Rare is not {} rare)return;
        g.PushState();
        if(rare.Catseye.Active&&rare.Catseye.Delay<1)DrawCatseye(g,board,rare);
        if(rare.Phoenix.Active)DrawExplosion(g,board,rare.Phoenix);
        g.PopState();
    }
    private static void DrawCatseye(Graphics g,CBoardBej3State board,NativeBlitzRareState rare)
    {
        var cat=rare.Catseye;float opacity=board.Float(0x1b8);Tint(g,opacity);g.SetDrawMode(1);
        Sprite(g,Res.IMAGE_BLACK_HOLE_COVER,160,160,cat.MainScale,cat.MainScale,-cat.MainAngle);
        // DrawCatsEye0x7b924..0x7b9d0 explicitly selects the first fifth.
        // The atlas declares one cel for the entire strip, so GetCelRect(0)
        // would spin all five images as one wide rectangle.
        Sprite(g,Res.IMAGE_BLACK_HOLE,160,160,cat.MainScale,cat.MainScale,cat.MainAngle,
            source:new(0,0,Res.IMAGE_BLACK_HOLE.mWidth/5,Res.IMAGE_BLACK_HOLE.mHeight));
        for(int i=0;i<6;i++)if((cat.RayBits&(1<<i))!=0)
        {
            var tile=Rare("LIGHTNING_TILE"+(rare.Rand()%3+1));int width=tile.mWidth,height=tile.mHeight;
            g.DrawImage(tile,160-width/2,height*i);g.DrawImage(tile,160-width/2,320-height-height*i);
            g.DrawImageRotated(tile,width*i,160-width/2,1.570795);g.DrawImageRotated(tile,320-width-width*i,160-width/2,1.570795);
        }
        g.SetDrawMode(0);
        if(cat.State is >=3 and <=6)
        {
            ReadOnlySpan<NativePoint> direction=[new(0,-1),new(-1,0),new(1,0),new(0,1)]; // 0x27eda0.
            for(int i=0;i<4;i++)Sprite(g,Rare("ANCHOVY"),160f+cat.WobbleX+direction[i].X*cat.Radius,
                160f+cat.WobbleY+direction[i].Y*cat.Radius,.2f,.2f,(i&1)!=0?-cat.OrbitAngle:cat.OrbitAngle);
        }
        Sprite(g,Rare("ANCHOVY"),(int)cat.WobbleX+160,(int)cat.WobbleY+160,cat.EyeScale,cat.EyeScale,cat.EyeAngle);
        if(cat.State is 4 or 5)Sprite(g,Rare("ANCHOVY_EYEPULSE"),(int)cat.WobbleX+188,(int)cat.WobbleY+178,cat.Pulse,cat.Pulse,cat.MainAngle);
        else if(cat.State==8)Sprite(g,Rare("EYE_FLARE"),160,160,cat.Pulse,cat.Pulse);
        if(cat.State is 4 or 5&&(cat.MiniTargetX!=-1000d||cat.MiniTargetY!=-1000d))
            Sprite(g,Rare("ANCHOVY"),(float)cat.MiniX,(float)cat.MiniY,cat.MiniScale,cat.MiniScale,cat.OrbitAngle);
        g.SetDrawMode(1);
        foreach(var laser in cat.Lasers)if(laser.Active)
        {
            Tint(g,opacity,laser.Color.R,laser.Color.G,laser.Color.B);
            Sprite(g,Rare("LASER"),laser.X+(int)cat.WobbleX,laser.Y+(int)cat.WobbleY,2,laser.Grow,laser.Angle);
        }
    }
    private static Color TrailColor(int index,int alpha)
    {
        ReadOnlySpan<Color> colors=[new(255,0,0),new(255,127,39),new(255,255,0),new(0,255,0),new(0,0,255),new(0,0,128),new(128,0,255)]; // 0x9084c -> 0x2d129c.
        var color=colors[index%7];color.A=(byte)Math.Clamp(alpha,0,255);Graphics.PremultiplyColour(ref color);return color;
    }
    private static void DrawExplosion(Graphics g,CBoardBej3State board,NativePhoenixExplosion phoenix)
    {
        float opacity=board.Float(0x1b4)*board.Float(0x1b8);
        if(phoenix.State==1)
        {
            for(int i=0;i<phoenix.Points.Count;i++)
            {
                var point=phoenix.Points[i];var c=PrismColor(phoenix.Color);
                g.SetDrawMode(1);Tint(g,opacity,c.R,c.G,c.B);Sprite(g,Rare("PHOENIX_KAMIKAZE"),(float)point.X,(float)point.Y,1.2f,1.2f,NativePhoenixExplosion.Angles[i]);
                g.SetDrawMode(0);Tint(g,opacity);Sprite(g,Rare("PHOENIX_KAMIKAZE"),(float)point.X,(float)point.Y,.8f,.8f,NativePhoenixExplosion.Angles[i]);
            }
            return;
        }
        trailPulse+=trailDirection*4f;
        if(trailPulse>=128f){trailPulse=128f;trailDirection=-trailDirection;}
        else if(trailPulse<=64f){trailPulse=64f;trailDirection=-trailDirection;}
        g.SetDrawMode(0);
        for(int i=0;i<phoenix.Trails.Count;i++)
        {
            var trail=phoenix.Trails[i];double dx=trail.EndX-trail.X,dy=trail.EndY-trail.Y;
            float length=(float)Math.Sqrt(dx*dx+dy*dy);if(length<=0f)continue;dx/=length;dy/=length;
            int segment=0;float remaining=length;
            while(remaining>0f)
            {
                float step=trail.Length,position=segment;
                if(step>remaining){position+=(remaining/step)-1f;step=remaining;}
                float center=trail.Length*position,half=step*.5f,width=trail.Width*.5f;
                int angle=((i*1024)&1024)^1536;float sin=NativeBoardTrig.Sin(angle),cos=NativeBoardTrig.Cos(angle);
                double cx=trail.X+dx*center,cy=trail.Y+dy*center;
                var first=TrailColor(segment,Math.Max((int)(trailPulse*opacity),1));var second=TrailColor(segment+1,first.A);
                if(i>=2)(first,second)=(second,first);
                TriVertex a=new((float)(cx+(double)(-half*cos-sin*width)),(float)(cy+(double)(sin*half-cos*width))){color=first};
                TriVertex b=new((float)(cx+(double)(half*cos-sin*width)),(float)(cy+(double)(-sin*half-cos*width))){color=second};
                TriVertex c=new((float)(cx+(double)(-half*cos+sin*width)),(float)(cy+(double)(sin*half+cos*width))){color=first};
                TriVertex d=new((float)(cx+(double)(half*cos+sin*width)),(float)(cy+(double)(-sin*half+cos*width))){color=second};
                g.DrawTriangle(a,b,c,Color.White,0);g.DrawTriangle(b,d,c,Color.White,0);remaining-=trail.Length;segment++;
            }
        }
    }
    public static void DrawOverlay(Graphics g,CBoardBej3State board)
    {
        var rare=board.Rare!;float opacity=board.Float(0x1b4)*board.Float(0x1b8);g.PushState();g.SetDrawMode(0);
        foreach(var ripple in rare.Phoenix.Ripples)
        {Tint(g,ripple.Alpha*opacity);Sprite(g,Rare("RAINBOW_CORONA"),(float)ripple.X,(float)ripple.Y,ripple.Scale,ripple.Scale);}
        var color=PrismColor(rare.Phoenix.Color);
        foreach(var smoke in rare.Phoenix.Smoke)
        {Tint(g,smoke.Alpha*opacity,color.R,color.G,color.B);if(smoke.Frame<20)g.DrawImageCel(Rare("PHOENIX_SMOKE_TRAIL"),(int)smoke.X,(int)smoke.Y,smoke.Frame);}
        // Native byte1659 remains set after the update reaches state7.
        if(rare.Prestige.Visible)DrawPrestige(g,board,rare.Prestige,opacity);
        g.PopState();
    }
    private static void DrawPrestige(Graphics g,CBoardBej3State board,NativePhoenixPrestige state,float opacity)
    {
        var app=(Bejeweled2App)GlobalStaticVars.gSexyAppBase;bool landscape=app.mWidth>app.mHeight;
        int top=landscape?(int)(382f/-2.1f+160f):160-(382>>1);float scale=landscape?.88f:1f;
        int height=(int)(382f*state.Height);var source=new TRect(0,0,280,height);int width=(int)(280f*scale),destinationHeight=(int)((382f*scale)*state.Height);
        Tint(g,(1f-state.Fade)*opacity);g.SetDrawMode(1);g.DrawImage(Rare("PHOENIX_PRESTIGE"),new TRect(20,top,width,destinationHeight),source);
        g.SetDrawMode(0);Tint(g,state.Fade*opacity);g.DrawImage(Rare("PHOENIX_PRESTIGE"),new TRect(20,top,width,destinationHeight),source);
        Tint(g,opacity);int ashTop=((app.mHeight+1)-board.Int(0x104))-(int)((100f+(int)(93f/2.5f))*(1f-state.Height));
        g.DrawImage(Rare("ASH_BACK"),240-320/2,ashTop);
        int y=(board.Int(0x30)-board.Int(0x104))-(int)((172f*1.2f)*state.Rise),x=244-320/2;
        if(state.State>2){g.DrawImage(Rare("WINKY_BODY"),x,y);g.DrawImage(Rare("ASH_TOP"),x-47+176/2,y-6);}
        Sprite(g,Rare("EYE_FLARE"),316-320/2,y+37,state.Wink,state.Wink);
        state.BeakX=279-320/2;state.BeakY=y+42;
        if(state.State==2)g.DrawImage(Rare("WINKY_EYES_CLOSE"),265-320/2,y+20);
        if(state.BeakOpen)g.DrawImage(Rare("WINKY_BEAK_OPEN"),(int)state.BeakX,(int)state.BeakY);
        foreach(var feather in state.Feathers)
        {
            if(feather.Chosen&&feather.VelocityY==0f){feather.X=state.BeakX;feather.Y=state.BeakY+22d;}
            Tint(g,feather.Alpha*opacity);Sprite(g,Rare(feather.Chosen?"PHOENIX_FEATHER_GOLD":"PHOENIX_FEATHER"),
                (float)feather.X,(float)feather.Y,feather.Scale,feather.Flipped?-feather.Scale:feather.Scale,feather.Angle);
            if(feather.VelocityY>=0f)
            {
                string amount=feather.Amount.ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
                // DrawFeathers0x7a4cc: original coin, combined centering,
                // 1.2/1.6 constants and gray FONT_TINY_TEXT baseline.
                int coinWidth=(int)(Res.IMAGE_BOOST_MENU_COIN.mWidth*1.2f);
                int left=(int)(feather.X-(double)(int)((coinWidth+Res.FONT_TINY_TEXT.StringWidth(amount))/1.6f));
                g.DrawImage(Res.IMAGE_BOOST_MENU_COIN,left,(int)(feather.Y+2d));
                g.SetFont(Res.FONT_TINY_TEXT);g.SetColor(new Color(51,51,51,(int)(feather.Alpha*opacity*255f)));
                g.DrawString(amount,left+coinWidth,(int)(feather.Y+Res.FONT_TINY_TEXT.GetAscent()));
            }
        }
        Tint(g,opacity);if(!state.BeakOpen)g.DrawImage(Rare("WINKY_BEAK_CLOSE"),(int)state.BeakX,(int)state.BeakY);
        if(state.WinkDelay>0&&state.Wink<=0f)g.DrawImage(Rare("WINKY_WINK"),305-320/2,y+20);
        g.DrawImage(Rare("ASH_FRONT"),160-320/2,ashTop+(int)(93f/2.5f));
        foreach(var fire in state.Fires){Tint(g,fire.Alpha*opacity);g.DrawImage(Rare("PHOENIX_FIRE"+(fire.Frame+1)),(int)fire.X,(int)fire.Y);}
    }
}
