namespace Sexy;

// Display adaptation only. Native screens/boards retain 320x480 / 480x320
// coordinates and timing; extra space surrounds that centered design canvas.
public sealed class OriginalViewport
{
    private int nativeWidth=320,nativeHeight=480;
    public TRect Bounds {get;private set;}=new(0,0,320,480);
    public TRect ClipBounds {get;private set;}=new(0,0,320,480);
    public TRect SafeBounds {get;private set;}=new(0,0,320,480);
    // Full drawable safe area for edge-to-edge popups; the ordinary UI keeps
    // its narrower SafeBounds at intermediate window aspect ratios.
    public TRect WindowSafeBounds {get;private set;}=new(0,0,320,480);
    public bool Expanded {get;private set;}
    public bool Refresh(int width,int height,ScreenScales scales)
    {
        nativeWidth=width;nativeHeight=height;
        var bounds=new TRect(0,0,width,height);
        var clip=bounds;
        float scale=scales.ScaleRatioMin;
        bool sameOrientation=(scales.mWidth>scales.mHeight)==(width>height);
        if(scale>0&&scales.mWidth>0&&scales.mHeight>0)
        {
            int x=(int)Math.Floor(-scales.TranslationX/scale+.0001),y=(int)Math.Floor(-scales.TranslationY/scale+.0001);
            int right=(int)Math.Ceiling((scales.mWidth-scales.TranslationX)/scale-.0001),bottom=(int)Math.Ceiling((scales.mHeight-scales.TranslationY)/scale-.0001);
            clip=new(x,y,right-x,bottom-y);
            if(sameOrientation&&(long)Math.Max(scales.mWidth,scales.mHeight)*2>=(long)Math.Min(scales.mWidth,scales.mHeight)*3)bounds=clip;
        }
        int left=Main.SafeInsetLeft==0?bounds.mX:Math.Max(bounds.mX,(int)Math.Ceiling(scales.InvMapTouchX(Main.SafeInsetLeft)));
        int top=Main.SafeInsetTop==0?bounds.mY:Math.Max(bounds.mY,(int)Math.Ceiling(scales.InvMapTouchY(Main.SafeInsetTop)));
        int safeRight=Main.SafeInsetRight==0?bounds.mX+bounds.mWidth:Math.Min(bounds.mX+bounds.mWidth,(int)Math.Floor(scales.InvMapTouchX(scales.mWidth-Main.SafeInsetRight)));
        int safeBottom=Main.SafeInsetBottom==0?bounds.mY+bounds.mHeight:Math.Min(bounds.mY+bounds.mHeight,(int)Math.Floor(scales.InvMapTouchY(scales.mHeight-Main.SafeInsetBottom)));
        var safe=new TRect(left,top,Math.Max(0,safeRight-left),Math.Max(0,safeBottom-top));
        int windowLeft=Main.SafeInsetLeft==0?clip.mX:Math.Max(clip.mX,(int)Math.Ceiling(scales.InvMapTouchX(Main.SafeInsetLeft))),
            windowTop=Main.SafeInsetTop==0?clip.mY:Math.Max(clip.mY,(int)Math.Ceiling(scales.InvMapTouchY(Main.SafeInsetTop))),
            windowRight=Main.SafeInsetRight==0?clip.mX+clip.mWidth:Math.Min(clip.mX+clip.mWidth,(int)Math.Floor(scales.InvMapTouchX(scales.mWidth-Main.SafeInsetRight))),
            windowBottom=Main.SafeInsetBottom==0?clip.mY+clip.mHeight:Math.Min(clip.mY+clip.mHeight,(int)Math.Floor(scales.InvMapTouchY(scales.mHeight-Main.SafeInsetBottom)));
        var windowSafe=new TRect(windowLeft,windowTop,Math.Max(0,windowRight-windowLeft),Math.Max(0,windowBottom-windowTop));
        bool changed=Bounds!=bounds||SafeBounds!=safe||ClipBounds!=clip||WindowSafeBounds!=windowSafe;
        Bounds=bounds;ClipBounds=clip;SafeBounds=safe;WindowSafeBounds=windowSafe;Expanded=bounds!=new TRect(0,0,width,height);return changed;
    }
    public void DrawBackground(Graphics g,Image image)
    {
        var effects=(GlobalStaticVars.gSexyAppBase as Bejeweled2App)?.SecretCodes;
        using var scope=effects?.BackgroundScope();
        if(effects?.DrawBackdrop(g,image,ClipBounds)==true)return;
        // Backgrounds always fill the drawable window, including the spare
        // area around a narrower native UI canvas at intermediate aspects.
        // Use the same subpixel UV path as transition meshes. DrawImage's
        // CPU source-rectangle clipping rounds off a fractional source pixel
        // when a cover-scaled image extends beyond the window.
        DrawBackdropQuad(g,image,BackgroundFrame(image),0,0,1,1);
        effects?.DrawNausea(g,image,BackgroundFrame(image));
    }
    private TRect BackgroundFrame(Image image)
    {
        var r=ClipBounds;double scale=Math.Max((double)r.mWidth/image.mWidth,(double)r.mHeight/image.mHeight);
        int width=(int)Math.Ceiling(image.mWidth*scale),height=(int)Math.Ceiling(image.mHeight*scale);
        return new(r.mX+(r.mWidth-width)/2,r.mY+(r.mHeight-height)/2,width,height);
    }
    // Texture coordinates for the original transition scene under its cover
    // transform. Derive them from the final window background, rather than
    // cropping to 3:2 first and magnifying that crop a second time.
    public Microsoft.Xna.Framework.Vector4 BackdropSceneMapping(Image image,int sceneWidth=0,int sceneHeight=0)
    {
        int w=sceneWidth==0?nativeWidth:sceneWidth,h=sceneHeight==0?nativeHeight:sceneHeight;
        float scale=Math.Max(ClipBounds.mWidth/(float)w,ClipBounds.mHeight/(float)h);
        float x=ClipBounds.mX+(ClipBounds.mWidth-w*scale)*.5f,y=ClipBounds.mY+(ClipBounds.mHeight-h*scale)*.5f;
        var frame=BackgroundFrame(image);
        return new((x-frame.mX)/frame.mWidth,(y-frame.mY)/frame.mHeight,w*scale/frame.mWidth,h*scale/frame.mHeight);
    }
    public static TRect CoverSource(Image image,int width,int height)
    {
        double scale=Math.Max((double)width/image.mWidth,(double)height/image.mHeight);
        int w=Math.Min(image.mWidth,(int)Math.Ceiling(width/scale)),h=Math.Min(image.mHeight,(int)Math.Ceiling(height/scale));
        return new((image.mWidth-w)/2,(image.mHeight-h)/2,w,h);
    }
    public void DrawBackdropRegion(Graphics g,Image image,TRect destination,TRect source,int sceneWidth=0,int sceneHeight=0,bool applySceneTransform=true)
    {
        if(destination.mWidth<=0||destination.mHeight<=0||source.mWidth<=0||source.mHeight<=0)return;
        int w=sceneWidth==0?nativeWidth:sceneWidth,h=sceneHeight==0?nativeHeight:sceneHeight;
        var m=BackdropSceneMapping(image,w,h);
        float u=m.X+source.mX/(float)w*m.Z,v=m.Y+source.mY/(float)h*m.W,
            right=u+source.mWidth/(float)w*m.Z,bottom=v+source.mHeight/(float)h*m.W;
        bool pushed=applySceneTransform&&PushSceneTransform();
        try{DrawBackdropQuad(g,image,destination,u,v,right,bottom);}
        finally{if(pushed)Graphics.PopTransform();}
    }
    private static void DrawBackdropQuad(Graphics g,Image image,TRect destination,float u,float v,float right,float bottom)
    {
        var a=new TriVertex(destination.mX,destination.mY,u,v);
        var b=new TriVertex(destination.mX+destination.mWidth,destination.mY,right,v);
        var c=new TriVertex(destination.mX,destination.mY+destination.mHeight,u,bottom);
        var d=new TriVertex(destination.mX+destination.mWidth,destination.mY+destination.mHeight,right,bottom);
        g.DrawTriangleTex(a,b,c,g.ImageTint,g.GetDrawMode(),image);g.DrawTriangleTex(b,d,c,g.ImageTint,g.GetDrawMode(),image);
    }
    public int TopOffset=>SafeBounds.mY;
    // Map a complete native transition scene to the same cover framing as its
    // backdrop. Normal gameplay/HUD coordinates remain unchanged.
    public bool PushSceneTransform()
    {
        if(ClipBounds==new TRect(0,0,nativeWidth,nativeHeight))return false;
        float scale=Math.Max((float)ClipBounds.mWidth/nativeWidth,(float)ClipBounds.mHeight/nativeHeight);
        float x=ClipBounds.mX+(ClipBounds.mWidth-nativeWidth*scale)*.5f,y=ClipBounds.mY+(ClipBounds.mHeight-nativeHeight*scale)*.5f;
        var transform=new XnaTransform2D(Microsoft.Xna.Framework.Matrix.CreateScale(scale,scale,1)*Microsoft.Xna.Framework.Matrix.CreateTranslation(x,y,0));
        Graphics.PushTransform(ref transform,true);return true;
    }
    public void DrawSceneImage(Graphics g,Image image,TRect destination,TRect source)
    {
        bool pushed=PushSceneTransform();
        try{g.DrawImage(image,destination,source);}finally{if(pushed)Graphics.PopTransform();}
    }
    public int BottomOffset(int nativeHeight)=>SafeBounds.mY+SafeBounds.mHeight-nativeHeight;
    public TRect CanvasRect(NativeSourceRect r)
    {
        var rect=new TRect(r.X,r.Y,r.Width,r.Height);
        return rect==new TRect(0,0,nativeWidth,nativeHeight)?ClipBounds:rect;
    }
    public void SetSlideStart(Widget widget,int direction,float start,NativeKeyInterpolator<NativePoint> keys)
    {
        if(ClipBounds==new TRect(0,0,GlobalStaticVars.gSexyAppBase.mWidth,GlobalStaticVars.gSexyAppBase.mHeight))return;
        var parent=widget.mParent.GetAbsPos();
        int left=ClipBounds.mX-(int)parent.mX,top=ClipBounds.mY-(int)parent.mY;
        var outside=direction switch
        {
            0=>new NativePoint(left+ClipBounds.mWidth,widget.mY),
            1=>new NativePoint(left-widget.mWidth,widget.mY),
            2=>new NativePoint(widget.mX,top-widget.mHeight),
            3=>new NativePoint(widget.mX,top+ClipBounds.mHeight),
            _=>new NativePoint(widget.mX,widget.mY)
        };
        keys.SetKey((int)(start*100f),outside,false,true);
    }
}
