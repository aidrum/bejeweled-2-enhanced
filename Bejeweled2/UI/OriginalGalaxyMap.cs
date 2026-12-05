using Microsoft.Xna.Framework;
using System.Text.Json;

namespace Sexy;

// PC GalaxyMap0x5bcff3/0x5bd50a/0x5bb7f5, with the user-requested
// unframed mobile layout. Native selection, ratings and coordinates are in
// PcGalaxyMap; safe-area/layout and font sizing are presentation adapters.
public sealed class OriginalGalaxyMap:Widget,ButtonListener
{
    private readonly Bejeweled2App app;
    private readonly JsonElement galaxy;
    private readonly PcPuzzleSprites sprites;
    private readonly PcStarfieldBackdrop backdrop;
    private readonly Action<int?> completed;
    private readonly OriginalPuzzleMapButton warp,close;
    private readonly int selectSound;
    private PcPuzzleDefinition preview=null!;
    private TRect mapRect,previewRect,descriptionRect,planetBar,safe,display;
    private float mapScale;
    private int titleX,titleY,tick;
    private float opacity;
    private int? destination;
    private bool closing,removed;
    public PcGalaxyMap State {get;}
    public TRect MapRect=>new(mapRect.mX+mX,mapRect.mY+mY,mapRect.mWidth,mapRect.mHeight);
    public OriginalGalaxyMap(Bejeweled2App app,JsonElement galaxy,PcPuzzleSprites sprites,PcPuzzleProgress progress,Action<int?> completed)
    {
        this.app=app;this.galaxy=galaxy;this.sprites=sprites;this.completed=completed;mZOrder=80;mClip=false;mMouseVisible=true;
        State=new(galaxy.EnumerateArray().Select(p=>new NativePoint(int.Parse(p.GetProperty("mapx").GetString()!),int.Parse(p.GetProperty("mapy").GetString()!))),progress.Ratings,progress.Planet*5+progress.Moon);
        backdrop=new(app);
        selectSound=app.mSoundManager.LoadSound("sounds/pc/planetselect.wav");
        warp=new(0,this,"WARP");close=new(1,this,"CLOSE");AddWidget(warp);AddWidget(close);
        LoadPreview();Layout();
    }
    public void Present()
    {app.mWidgetManager.AddWidget(this);app.mWidgetManager.AddBaseModal(this);app.ModalOpen();}
    private void LoadPreview()
    {
        var moon=galaxy[State.Selected/5].GetProperty("moons")[State.Selected%5];
        preview=PcPuzzleDefinition.Read(ContentFS.ReadAllBytes("puzzles/Galaxy One/"+moon.GetProperty("file").GetString()));
    }
    private void Layout()
    {
        safe=app.Viewport.SafeBounds;display=app.Viewport.ClipBounds;Resize(display.mX,display.mY,display.mWidth,display.mHeight);
        int sx=safe.mX-mX,sy=safe.mY-mY,w=safe.mWidth,h=safe.mHeight;
        titleX=sx+w/2;titleY=sy+24;
        if(!app.IsLandscape())
        {
            planetBar=new(sx+w/2-78,sy+50,156,39);
            int footer=sy+h-137;
            previewRect=new(sx+3,footer,103,119);descriptionRect=new(sx+w-100,footer,97,132);
            warp.Resize(sx+w/2-54,footer+13,108,43);close.Resize(sx+w/2-54,footer+79,108,43);
            FitMap(new(sx,sy+93,w,Math.Max(1,footer-sy-98)));
        }
        else
        {
            int controls=162,right=sx+w-controls;
            titleX=sx+(w-controls)/2;
            planetBar=new(right+3,sy+3,156,39);
            previewRect=new(right+3,sy+44,77,89);descriptionRect=new(right+83,sy+44,76,169);
            warp.Resize(right+3,sy+217,156,43);close.Resize(right+3,sy+h-49,156,43);
            FitMap(new(sx,sy+50,Math.Max(1,w-controls-3),h-53));
        }
    }
    private void FitMap(TRect area)
    {
        mapScale=Math.Min(area.mWidth/680f,area.mHeight/510f);
        int w=(int)Math.Round(680*mapScale),h=(int)Math.Round(510*mapScale);
        mapRect=new(area.mX+(area.mWidth-w)/2,area.mY+(area.mHeight-h)/2,w,h);
    }
    public override void Update()
    {
        base.Update();tick++;State.Update();backdrop.Update();
        if(safe!=app.Viewport.SafeBounds||display!=app.Viewport.ClipBounds)Layout();
        opacity=Math.Clamp(opacity+(closing?-.05f:.05f),0,1);
        warp.SetDisabled(closing||opacity<1);close.SetDisabled(closing||opacity<1);
        if(closing&&opacity==0&&!removed)
        {
            removed=true;app.mWidgetManager.RemoveBaseModal(this);app.mWidgetManager.RemoveWidget(this);app.ModalClose();
            completed(destination);Dispose();return;
        }
        MarkDirty();
    }
    public override void Draw(Graphics g)
    {
        // The backdrop fills even the notch/letterbox region. Only markers
        // and controls observe safe bounds; there is no outer map frame.
        backdrop.Draw(g,mWidth,mHeight);
        for(int p=0;p<17;p++)DrawPlanet(g,p);
        g.SetColor(Color.White);g.SetColorizeImages(true);g.SetDrawMode(0);
        float titleScale=Math.Min(.82f,(app.IsLandscape()?mapRect.mWidth-12: safe.mWidth-20)/(float)sprites.Region("mapTitle").mWidth);
        sprites.DrawCentered(g,"mapTitle",titleX,titleY,titleScale,Color.White);
        DrawNameBar(g,planetBar);
        string name=galaxy[State.Selected/5].GetProperty("name").GetString()!;
        float nameScale=Math.Min(.90f,(planetBar.mWidth-18f)/Res.FONT_TEXT.StringWidth(name));
        Text(g,name,planetBar.mX+planetBar.mWidth*.5f,CenteredBaseline(planetBar,nameScale),nameScale,true);
        DrawPreview(g);DrawDescription(g);
        if(opacity<1)
        {g.SetColor(new Color(0,0,0,(int)((1-opacity)*255)));g.FillRect(0,0,mWidth,mHeight);}
    }
    private void DrawPlanet(Graphics g,int planet)
    {
        NativePoint point=State.PlanetPosition(planet);int count=State.SolvedCount(planet);
        float x=point.X,y=point.Y;
        if(planet==16)
        {Effect("mapSunSwirl",x-64,y-64,-tick*.004,Color.White,true);Sprite("mapPlanet16",x,y);return;}
        if(count==5)Effect("mapPlanetComplete",x-77,y-77,tick*.004,Color.White);
        else if(count>=4)Effect("mapPlanetSelect",x-33,y-33,tick*.003,Color.White);
        for(int m=0;m<5;m++)
        {
            var pos=State.MoonPosition(planet,m);float glow=State.Highlights[planet*5+m];
            if(glow>0)Effect("mapMoonSelect",pos.X-26,pos.Y-26,tick*.01,new Color(255,255,255,(int)(glow*255)));
        }
        bool unlocked=State.Unlocked(planet);Sprite(unlocked?"mapPlanet"+planet.ToString("D2"):"mapLockedPlanet",x,y);
        for(int m=0;m<5;m++)
        {
            var pos=State.MoonPosition(planet,m);bool solved=State.Solved(planet,m);
            Sprite(solved?"mapSolvedMoon"+planet.ToString("D2"):unlocked?"mapMoon"+planet.ToString("D2"):"mapLockedMoon",pos.X,pos.Y);
            if(unlocked&&!solved)
            {
                // Original PC question marks: HSL(phase,90,170), alpha160.
                uint rgb=NativeColorMath.HslToArgb((int)(tick*3.01)%255,90,170);
                Sprite("mapQuestion",pos.X+5,pos.Y+2,new Color((int)(rgb>>16&255),(int)(rgb>>8&255),(int)(rgb&255),160));
            }
        }
        void Sprite(string name,float px,float py,Color? color=null)
        {TRect s=sprites.Region(name);g.SetDrawMode(0);g.SetColorizeImages(true);g.SetColor(color??Color.White);sprites.DrawCentered(g,name,mapRect.mX+(px+s.mWidth*.5f)*mapScale,mapRect.mY+(py+s.mHeight*.5f)*mapScale,mapScale,color??Color.White);}
        void Effect(string name,float px,float py,double angle,Color color,bool additive=false)
        {
            // PC offsets are top-left positions, including the asymmetric
            //70x71 moon glow. Share the sprites' fractional transform so
            // separate destination rounding cannot move a glow off its moon.
            var r=sprites.Region(name);
            sprites.DrawCentered(g,name,mapRect.mX+(px+r.mWidth*.5f)*mapScale,mapRect.mY+(py+r.mHeight*.5f)*mapScale,mapScale,color,angle,additive);
        }
    }
    private void DrawPreview(Graphics g)
    {
        g.SetColor(Color.White);g.SetColorizeImages(true);g.SetDrawMode(0);
        var panel=new TRect(previewRect.mX,previewRect.mY,previewRect.mWidth,previewRect.mWidth);
        DrawPanel(g,panel);
        // Native18px gems/17px stride, centered inside the mobile panel.
        float fit=(panel.mWidth-18)/137f;
        for(int i=0;i<64;i++)if(preview.Cells[i] is {} cell)
            sprites.DrawPartCentered(g,"mapSmallGems",new(0,cell.Color*18,18,18),panel.mX+9+(i%8*17+9)*fit,panel.mY+9+(i/8*17+9)*fit,fit);
        string name=galaxy[State.Selected/5].GetProperty("moons")[State.Selected%5].GetProperty("name").GetString()!;
        float scale=Math.Min(.72f,(previewRect.mWidth-8f)/Res.FONT_TEXT.StringWidth(name));
        var label=new TRect(previewRect.mX-2,panel.mY+panel.mHeight-1,previewRect.mWidth+4,28);
        DrawNameBar(g,label);
        Text(g,name,label.mX+label.mWidth*.5f,CenteredBaseline(label,scale),scale,true);
    }
    private void DrawDescription(Graphics g)
    {
        g.SetDrawMode(0);g.SetColor(Color.White);g.SetColorizeImages(true);DrawPanel(g,descriptionRect);
        string description=galaxy[State.Selected/5].GetProperty("desc").GetString()!;
        float scale=.85f;Font font=Res.FONT_TINY_TEXT;
        int pad=14,top=14;
        int width=descriptionRect.mWidth-pad*2,height=descriptionRect.mHeight-top-10;
        // Authored PC descriptions, wrapped to the adapted native panel.
        var lines=Wrap();
        while(lines.Height*scale>height&&scale>.35f)
        {
            scale-=.025f;lines=Wrap();
        }
        foreach(var line in lines.Lines)Text(g,line.Text,descriptionRect.mX+pad+line.X*scale,descriptionRect.mY+top+line.Baseline*scale,scale,false,font);
        (IReadOnlyList<NativeTextLine> Lines,int Height) Wrap()=>NativePlainText.Compose(description,(int)(width/scale),font.StringWidth,font.CharWidthKern,font.GetAscent(),font.GetLineSpacing(),-1);
    }
    private static float CenteredBaseline(TRect r,float scale)=>r.mY+(r.mHeight-Res.FONT_TEXT.GetHeight()*scale)*.5f+Res.FONT_TEXT.GetAscent()*scale;
    private static void DrawNameBar(Graphics g,TRect r)
    {
        // Main menu Action/purple cel, using its normal pill geometry and
        // high-resolution artwork override. The separate ring is never drawn.
        var image=Res.IMAGE_MAINMENU_BUTTONS;var ring=Res.IMAGE_MAINMENU_BUTTON_RING;
        float scale=r.mHeight/(float)ring.mHeight*1.15f;
        var source=image.GetCelRect(1);
        var geometry=new NativePodButton{Width=(int)Math.Round((r.mWidth+8)/scale)+source.mWidth-ring.mWidth,
            Height=ring.mHeight,NormalRect=new(source.mX,source.mY,source.mWidth,source.mHeight)};
        geometry.ComputeFrames(new(0,0,ring.mWidth,ring.mHeight),null);
        Matrix matrix=Matrix.CreateTranslation(-g.mTransX,-g.mTransY,0)*Matrix.CreateScale(scale,scale,1)*
            Matrix.CreateTranslation(g.mTransX+r.mX-4-geometry.RingFrame.X*scale,g.mTransY+r.mY+(r.mHeight-ring.mHeight*scale)*.5f,0);
        var pill=geometry.PillFrame;
        DrawTransformed(g,matrix,()=>
        {g.SetDrawMode(0);g.SetColorizeImages(true);g.SetColor(Color.White);g.DrawImageBox(source,new(pill.X,pill.Y,pill.Width,pill.Height),image);});
    }
    private static void DrawPanel(Graphics g,TRect r)
    {
        // Original162px Shell Alert background; keep its border/corners
        // at half size, stretching only the nine-slice interior.
        Matrix matrix=Matrix.CreateTranslation(-g.mTransX,-g.mTransY,0)*Matrix.CreateScale(.5f,.5f,1)*Matrix.CreateTranslation(g.mTransX+r.mX,g.mTransY+r.mY,0);
        DrawTransformed(g,matrix,()=>{g.SetColorizeImages(true);g.SetColor(Color.White);g.SetDrawMode(0);g.DrawImageBox(new TRect(0,0,r.mWidth*2,r.mHeight*2),Res.IMAGE_ALERT_BG);});
    }
    internal static void Text(Graphics g,string text,float x,float baseline,float scale,bool center,Font? font=null,Color? color=null)
    {
        font??=Res.FONT_TEXT;
        Matrix matrix=Matrix.CreateTranslation(-g.mTransX,-g.mTransY,0)*Matrix.CreateScale(scale,scale,1)*Matrix.CreateTranslation(g.mTransX+x,g.mTransY+baseline,0);
        DrawTransformed(g,matrix,()=>{g.SetColor(color??Color.White);g.SetDrawMode(0);g.SetFont(font);g.DrawString(text,center?-font.StringWidth(text)/2:0,0);});
    }
    internal static void DrawTransformed(Graphics g,Matrix matrix,Action draw)
    {
        TRect clip=g.mClipRect;Matrix inverse=Matrix.Invert(matrix);
        Vector2[] points=[new(clip.mX,clip.mY),new(clip.mX+clip.mWidth,clip.mY),new(clip.mX,clip.mY+clip.mHeight),new(clip.mX+clip.mWidth,clip.mY+clip.mHeight)];
        for(int i=0;i<points.Length;i++)points[i]=Vector2.Transform(points[i],inverse);
        int left=(int)Math.Floor(points.Min(p=>p.X)),top=(int)Math.Floor(points.Min(p=>p.Y)),right=(int)Math.Ceiling(points.Max(p=>p.X)),bottom=(int)Math.Ceiling(points.Max(p=>p.Y));
        g.PushState();g.mClipRect=new(left,top,right-left,bottom-top);var transform=new XnaTransform2D(matrix);Graphics.PushTransform(ref transform,true);
        try{draw();}
        finally{Graphics.PopTransform();g.PopState();}
    }
    public override void MouseDown(int x,int y,int clicks)
    {
        if(closing||opacity<1)return;
        var result=State.SelectAt((int)((x-mapRect.mX)/mapScale),(int)((y-mapRect.mY)/mapScale));
        switch(result)
        {
            case PcGalaxyMapSelection.Selected:app.PlaySample(selectSound);LoadPreview();break;
            case PcGalaxyMapSelection.Activate:Finish(State.Selected);break;
            case PcGalaxyMapSelection.Locked:
                app.PlaySample(Res.SOUND_BAD);
                app.ShowBoardAlert(new(13,"This planet will not be available until you solve 4 out of 5 puzzles on all the planets up to this one.",1002,"OK","Planet is Locked"));break;
        }
    }
    public void Close()=>Finish(null);
    private void Finish(int? selected){if(closing)return;destination=selected;closing=true;}
    public void ButtonDepress(int id)=>Finish(id==0?State.Selected:null);
    public void ButtonPress(int id)=>app.PlaySample(Res.SOUND_CLICK);
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}public void ButtonMouseEnter(int id){}public void ButtonMouseLeave(int id){}public void ButtonMouseMove(int id,int x,int y){}
    public override void Dispose(){backdrop.Dispose();app.mSoundManager.ReleaseSound((uint)selectSound);foreach(var b in mWidgets.ToArray()){RemoveWidget(b);b.Dispose();}base.Dispose();}
}
