using Microsoft.Xna.Framework;

namespace Sexy;

// Native Sexy::Hyperspace. Update/geometry live in Core; graphics and current
// backdrop ownership belong to this host. Rendering follows 0x0002ee80, including
// its state 1 -> 2 transition (the board observes state 2 before loading images).
public sealed class HyperspaceWidget : Widget
{
    public NativeHyperspace State {get;}
    private readonly CBoardBej2State board;
    private readonly Func<Image> nextBackdrop;
    private readonly Action playWhirlpoolEndSound;
    private readonly bool centeredBackdrop;

    public HyperspaceWidget(CBoardBej2State board,Func<Image> nextBackdrop,Action playWhirlpoolEndSound,bool centeredBackdrop=false)
    {
        State=new(((Bejeweled2App)GlobalStaticVars.gSexyAppBase).Preferences.SlowHyperspace);
        this.board=board;this.nextBackdrop=nextBackdrop;this.playWhirlpoolEndSound=playWhirlpoolEndSound;this.centeredBackdrop=centeredBackdrop;
        mMouseVisible=false;mClip=false;
        Resize(0,0,board.NativeAppWidth,board.NativeAppHeight); // Native 0x0002ee48.
    }
    public override void Update()
    {
        // Core accounts for the native base tick in each DoUpdate. Do not add
        // a second framework base tick when running the original 3/4x cadence.
        State.Update(board.PauseCount,board.DoubleUpdateMode,board.NativeAppWidth,board.NativeAppHeight,playWhirlpoolEndSound);
        MarkDirty();
    }
    private float F(int at)=>State.Geometry.Float(at);
    private static int Pixels(double value)=>(int)(value*480.0*.0009765625);

    public override void Draw(Graphics g)
    {
        bool pushed=((Bejeweled2App)GlobalStaticVars.gSexyAppBase).Viewport.PushSceneTransform();
        try{DrawOriginal(g);}finally{if(pushed)Graphics.PopTransform();}
    }
    private void DrawOriginal(Graphics g)
    {
        if(State.State==1)State.State=2;
        bool landscape=board.NativeAppWidth>board.NativeAppHeight;
        int referenceWidth=landscape?1024:768,referenceHeight=landscape?768:1024;
        int offsetX=landscape?0:-20,offsetY=landscape?-20:0;
        float progress=F(0x1a94);
        if(State.Loading)
        {
            g.SetDrawMode(0);
            float cube=(progress*progress)*progress;
            int width=Math.Min(referenceWidth,(int)(referenceWidth*(.2+(double)cube*.95)));
            int height=Math.Min(referenceHeight,(int)(referenceHeight*(.2+(double)cube*.95)));
            float centerX=(progress*referenceWidth)*.5f+(1f-progress)*F(0x1914);
            float centerY=(progress*referenceHeight)*.5f+(1f-progress)*F(0x1918);
            Image backdrop=nextBackdrop();
            // Reveal the animated backdrop already painted by the board.
            // The native exit layer contains the next level's static image.
            if(width>0 && height>0&&!((Bejeweled2App)GlobalStaticVars.gSexyAppBase).SecretCodes.ReplacesTransitionBackdrop)
            {
                int shade=Math.Clamp((int)(progress*300f),0,255);
                g.SetColorizeImages(true);g.SetColor(new Color(shade,shade,shade));
                // Native tunnel references overscan360x480/480x360. PC images
                // must exit at the same centered crop as the gameplay viewport.
                var destination=new TRect((centeredBackdrop?offsetX:0)+Pixels(centerX-width/2),(centeredBackdrop?offsetY:0)+Pixels(centerY-height/2),Pixels(width),Pixels(height));
                if(centeredBackdrop)
                {
                    var viewport=((Bejeweled2App)GlobalStaticVars.gSexyAppBase).Viewport;
                    viewport.DrawBackdropRegion(g,backdrop,destination,new(offsetX,offsetY,Pixels(referenceWidth),Pixels(referenceHeight)),applySceneTransform:false);
                }
                else g.DrawImage(backdrop,destination,OriginalViewport.CoverSource(backdrop,Pixels(referenceWidth),Pixels(referenceHeight)));
                g.SetColorizeImages(false);
            }
            int tunnelSize=(int)((double)F(0x191c)*2.5);
            var tunnelDestination=new TRect(offsetX+Pixels(F(0x1914)-tunnelSize/2),offsetY+Pixels(F(0x1918)-tunnelSize/2),Pixels(tunnelSize),Pixels(tunnelSize));
            if(progress<1f)g.DrawImage(Res.IMAGE_TUNNEL_END,tunnelDestination,new TRect(0,0,120,120));
        }
        if(progress<1f)
        {
            Image texture=Res.Image(State.Loading?"IMAGE_HYPERSPACE":"IMAGE_HYPERSPACE_INITIAL");
            // Native Draw0x2ee80, 0x2f85c..0x2f884: triangle draw mode is
            // !Loading (additive entrance, normal interior), not the filtering
            // argument. The following argument stays true in both phases.
            var drawMode=State.Loading?Graphics.DrawMode.DRAWMODE_NORMAL:Graphics.DrawMode.DRAWMODE_ADDITIVE;
            int shade=64;
            // Original renders the far rings first, each as twenty quads, and
            // fixes UV seams across the final segment and wrapped ring phase.
            for(int row=16;row>=0;row--,shade+=20)
            {
                Color tint=new(Math.Min(shade,255),Math.Min(shade,255),Math.Min(shade,255));
                for(int col=0;col<20;col++)
                {
                    TriVertex a=Vertex(row,col),b=Vertex(row,(col+1)%20),c=Vertex(row+1,col),d=Vertex(row+1,(col+1)%20);
                    if(a.v<0f)continue;
                    if(col==19){b.u+=1f;d.u+=1f;}
                    if(a.v>c.v){c.v+=1f;d.v+=1f;}
                    g.DrawTriangleTex(a,b,c,tint,drawMode,texture,true);
                    g.DrawTriangleTex(b,c,d,tint,drawMode,texture,true);
                }
            }
        }
        if(State.Loading && progress<1f)
        {
            g.SetDrawMode(1);g.SetColorizeImages(true);
            int shade=Math.Min((int)(progress*400f),255);
            if(shade>0)
            {
                g.SetColor(new Color(shade,shade,shade));
                int size=(int)(F(0x191c)*5f),pixelSize=unchecked(size*480+479)/1024;
                var destination=new TRect((int)(offsetX+(double)(F(0x1914)-size/2)*480.0*.0009765625),
                    (int)(offsetY+(double)(F(0x1918)-size/2)*480.0*.0009765625),pixelSize,pixelSize);
                g.DrawImage(Res.IMAGE_FIRE_RING,destination,new TRect((State.Tick/2%10)*100,0,100,100));
            }
            g.SetColorizeImages(false);g.SetDrawMode(0);
        }
        if(F(0x1aa4)>0)
        {
            g.SetColor(new Color(255,255,255,Math.Min((int)((double)F(0x1aa4)*255.0),255)));
            g.FillRect(GlobalStaticVars.gSexyAppBase.DisplayRect);
        }
        TriVertex Vertex(int row,int col)
        {
            int at=0xd0+row*0x16c+col*16;
            // Preserve double multiply/order before the final float conversion.
            return new((float)(offsetX+(double)F(at+44)*480.0*.0009765625),
                (float)(offsetY+(double)F(at+48)*480.0*.0009765625),F(at+52),F(at+56));
        }
    }
}
