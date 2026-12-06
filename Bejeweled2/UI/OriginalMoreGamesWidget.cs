using Microsoft.Xna.Framework;

namespace Sexy;

// MoreGamesDialog0x417dc, using original setup/transition/list logic. Files
// prefer a complete downloaded net_content snapshot, then the bundle.
public sealed class OriginalMoreGamesWidget : OriginalInterfaceWidget,ButtonListener
{
    private readonly OriginalFancyTextWidget text;
    private readonly OriginalPodButton back;
    private readonly ScrollWidget scroll=new();
    private readonly MoreGamesList list;
    private readonly ScrollSnapshot transition;
    private readonly NativeMoreGamesLayoutCalls layout;
    private readonly NativeMoreGamesTransitionCalls transitions;
    private string lexText="";
    private MoreGamesCatalog? attemptedDownload;

    public OriginalMoreGamesWidget(OriginalInterfaceHost host):base(host)
    {
        text=new(Res.FONT_TEXT){mMouseVisible=false};AddWidget(text);
        list=new(app);list.Resize(0,0,320,0);LoadEmUp();
        scroll.EnableIndicators(Res.IMAGE_SCROLL_INDICATOR);scroll.AddWidget(list);AddWidget(scroll);
        back=new(1,this,Res.IMAGE_SMALL_BUTTONS,new(105,0,105,52),Res.IMAGE_SMALL_BUTTON_RING,"BACK",Res.FONT_BUTTON);AddWidget(back);
        transition=new(scroll);transition.SetVisible(false);AddWidget(transition);
        NativeUiWidget Geometry(Widget w)=>new(()=>new(w.mX,w.mY,w.mWidth,w.mHeight),r=>w.Resize(r.X,r.Y,r.Width,r.Height));
        layout=new(SetVisible,(w,h)=>Resize(0,0,w,h),Geometry(text),Geometry(back),Geometry(scroll),Geometry(list),Res.FONT_TEXT.GetHeight,
            (l,t,r,b)=>scroll.SetScrollInsets(new(l,t,r,b)),scroll.EnableOverlays,()=>scroll.ScrollToMin(false),
            (top,x,y)=>scroll.AddOverlayImage(top?Res.IMAGE_MORE_GAMES_LIST_TOP_OV:Res.IMAGE_MORE_GAMES_LIST_BOTTOM_OV,new(x,y)),
            c=>scroll.SetColor(0,new Color(c.R,c.G,c.B,c.A)),scroll.EnableBackgroundFill,Compose,
            (l,t,r,b)=>scroll.SetIndicatorsInsets(new(l,t,r,b)),scroll.FlashIndicators);
        transitions=new((id,d,s,e)=>{if(id==0)text.SlideIn(d,s,e);else if(id==1)transition.Slide(d,s,e);else back.SlideIn(d,s,e);},
            (id,s,e)=>{if(id==0)text.FadeOut(s,e);else if(id==1)transition.Fade(s,e);else back.FadeOut(s,e);},SetTransitionDuration);
    }
    // LoadEmUp0x406a4 / AddRow0x401a4. iOS checks a downloaded directory,
    // then falls back to its bundle. Image creation remains on the game thread.
    private void LoadEmUp()
    {
        attemptedDownload=app.MoreGames.Current;
        if(attemptedDownload is {} downloaded&&LoadCatalog(downloaded))return;
        byte[]? xml=ContentFS.ReadAllBytes("net_content/more_games.xml");
        if(xml is not null)LoadCatalog(MoreGamesCatalog.Parse(xml));
    }
    private bool LoadCatalog(MoreGamesCatalog catalog)
    {
        var rows=new List<(Image Image,string Link)>();
        try
        {
            foreach(var entry in catalog.Entries)
            {
                if(entry.IsThisGame)continue;
                Image? image=catalog.Directory is {} directory?
                    new Image(ImageFileLoader.LoadFile(GlobalStaticVars.g.GraphicsDevice,Path.Combine(directory,entry.Image))):
                    app.GetImage("net_content/"+entry.Image,false);
                if(image is null)throw new IOException("Missing More Games banner: "+entry.Image);
                rows.Add((image,entry.Link));
            }
            list.ClearRows();foreach(var row in rows)list.AddRow(row.Image,row.Link);
            lexText=catalog.Text;
            Console.WriteLine($"[more-games] loaded {list.Model.Rows.Count} {(catalog.Directory is null?"packaged":"downloaded")} banners; text={lexText}");
            return true;
        }
        catch(Exception error)when(error is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            foreach(var row in rows)row.Image.Dispose();
            System.Diagnostics.Debug.WriteLine("More Games images unavailable: "+error.Message);return false;
        }
    }
    public void RefreshDownloadedContent()
    {
        if(ReferenceEquals(attemptedDownload,app.MoreGames.Current))return;
        LoadEmUp();RefreshViewportLayout();MarkDirty();
    }
    private void Compose()
    {
        var c=new NativeFancyText{Width=text.mWidth,Height=text.mHeight};c.Clear();
        c.Font=OriginalFancyTextWidget.Metrics(0,Res.FONT_TEXT);c.Color=new(255,255,255,255);c.Alignment=0;
        c.AddWrappedText(lexText);c.NewLine(0);c.ComposeFinish(2);text.Composition=c;
    }
    protected override void SetupLayout(int state,uint role,int direction)
    {
        NativeMoreGames.Layout(app.mWidth,app.mHeight,direction,
            Res.IMAGE_MORE_GAMES_LIST_TOP_OV.mHeight,Res.IMAGE_MORE_GAMES_LIST_BOTTOM_OV.mHeight,layout);
        if(!app.Viewport.Expanded)return;
        var safe=app.Viewport.SafeBounds;
        int bottom=safe.mY+safe.mHeight;
        text.Move(text.mX,safe.mY);
        back.Move(back.mX,bottom-back.mHeight);
        int top=direction==1?safe.mY:text.mY+text.mHeight;
        int end=direction==1?bottom:back.mY-10;
        scroll.Resize(scroll.mX,top,scroll.mWidth,Math.Max(0,end-top));
        list.Resize(list.mX,list.mY,scroll.mWidth,list.mHeight);
        if(direction==1)scroll.EnableOverlays(false);
        else scroll.AddOverlayImage(Res.IMAGE_MORE_GAMES_LIST_BOTTOM_OV,new(0,scroll.mHeight-Res.IMAGE_MORE_GAMES_LIST_BOTTOM_OV.mHeight));
        Compose();scroll.ScrollToMin(false);
    }
    protected override void BeginEntrance(int state,uint role,int direction)=>NativeMoreGames.Enter(direction,transitions);
    protected override void BeginExit(int state,uint role,int direction)=>NativeMoreGames.Exit(transitions);
    public void ButtonDepress(int id)=>NativeMoreGames.Button(id,app.SetUiState);
    public void ButtonPress(int id)=>app.PlaySample(Res.SOUND_CLICK);
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}
    public void ButtonMouseEnter(int id){}
    public void ButtonMouseLeave(int id){}
    public void ButtonMouseMove(int id,int x,int y){}
    public override void Dispose(){list.Dispose();transition.Dispose();base.Dispose();}

    private sealed class MoreGamesList(Bejeweled2App app) : Widget
    {
        public NativeMoreGamesList Model {get;}=new();
        private readonly List<Image> images=[];
        public void ClearRows()
        {
            Model.Cancel();Model.Rows.Clear();foreach(var image in images)image.Dispose();images.Clear();
            Resize(0,0,mWidth,0);
        }
        public void AddRow(Image image,string link)
        {
            // Supplied banners now have twice the original pixel resolution.
            // Fit their full artwork inside the native tray, keeping source
            // texels/aspect and the original row/input/scroll geometry.
            int trayWidth=Res.IMAGE_MORE_GAMES_TRAY_BG.mWidth,trayHeight=Res.IMAGE_MORE_GAMES_TRAY_BG.mHeight;
            double scale=Math.Min(1d,Math.Min((double)trayWidth/image.mWidth,(double)trayHeight/image.mHeight));
            int width=(int)Math.Round(image.mWidth*scale),height=(int)Math.Round(image.mHeight*scale);
            images.Add(image);Model.AddRow(images.Count,width,height,link,
                trayWidth,trayHeight,r=>base.Resize(r.X,r.Y,r.Width,r.Height));
        }
        public override void Resize(int x,int y,int w,int h){base.Resize(x,y,w,h);Model.Resize(new(x,y,w,h));}
        public override void Draw(Graphics g)=>Model.Draw(g.SetColorizeImages,c=>g.SetColor(new Color(c.R,c.G,c.B,c.A)),
            (id,x,y)=>
            {
                if(id<0)g.DrawImage(id==-1?Res.IMAGE_MORE_GAMES_TRAY_BG:Res.IMAGE_MORE_GAMES_TRAY_OV,x,y);
                else
                {
                    var row=Model.Rows[id-1];var banner=images[id-1];
                    g.DrawImage(banner,new TRect(x,y,row.ImageWidth,row.ImageHeight),new TRect(0,0,banner.mWidth,banner.mHeight));
                }
            });
        private void Press(int dialog,int row)=>app.PlaySample(Res.SOUND_CLICK);
        // Host adaptation requested by the user: the iOS callback fades/stops
        // music at0x3fb80. External launches here use Main's existing focus
        // PauseMusic/ResumeMusic lifecycle, retaining the channel and position.
        private void Depress(int dialog,int row)=>NativeMoreGames.OpenRow(dialog,row,Model,app.OpenURL,_=>{});
        public override void TouchBegan(_Touch t){Model.Begin(t.location.x,t.location.y,Press);MarkDirty();}
        public override void TouchMoved(_Touch t){Model.Move(t.location.x,t.location.y);MarkDirty();}
        public override void TouchEnded(_Touch t){Model.End(t.location.x,t.location.y,Depress);MarkDirty();}
        public override void TouchesCanceled(){Model.Cancel();MarkDirty();}
        public override void MouseDown(int x,int y,int code){Model.Begin(x,y,Press);MarkDirty();}
        public override void MouseDrag(int x,int y){Model.Move(x,y);MarkDirty();}
        public override void MouseUp(int x,int y,int code){Model.End(x,y,Depress);MarkDirty();}
        public override void Dispose(){foreach(var image in images)image.Dispose();images.Clear();base.Dispose();}
    }

    // Single-widget slide-in/fade-out paths of WidgetTransition:0x60748,
    // 0x60658, setup0x5ebc0, snapshot0x5e964, Update0x5ff14, Draw0x5f19c.
    // Original snapshot ownership is adapted to MonoGame render targets.
    private sealed class ScrollSnapshot(ScrollWidget target) : Widget
    {
        private MemoryImage? snapshot;
        private readonly NativeKeyInterpolator<NativePoint> position=NativeKeyInterpolators.Point();
        private readonly NativeKeyInterpolator<float> alpha=NativeKeyInterpolators.Float();
        private int tick,duration;
        private bool entering;
        private void Setup(bool enter,float end)
        {
            entering=enter;tick=0;duration=(int)(end*100f);position.Clear();alpha.Clear();
            Resize(target.mX,target.mY,target.mWidth,target.mHeight);
            if(snapshot is null || snapshot.mWidth<mWidth || snapshot.mHeight<mHeight)
            {snapshot?.Dispose();snapshot=new();snapshot.Create(mWidth,mHeight);}
            bool wasInFrame=Graphics.IsSpriteBatchBegun();var g=Graphics.GetNew(snapshot);
            try{g.Clear(Color.Transparent);target.DrawAll(new(){mOverFlags=12,mUnderFlags=12,mIsOver=true},g);}
            finally{g.EndOffscreen(wasInFrame);}
            target.SetVisible(false);SetVisible(true);mMouseVisible=false;
        }
        public void Slide(int direction,float start,float end)
        {
            Setup(true,end);NativePoint destination=new(mX,mY);
            NativePoint outside=direction switch{0=>new(mParent.mWidth,mY),1=>new(-mWidth,mY),2=>new(mX,-mHeight),3=>new(mX,mParent.mHeight),_=>destination};
            position.SetKey((int)(start*100f),outside,false,true);position.SetKey(duration,destination,true,true);
        }
        public void Fade(float start,float end)
        {Setup(false,end);alpha.SetKey((int)(start*100f),1,false,true);alpha.SetKey(duration,0,false,true);}
        public override void Update()
        {
            tick=unchecked(tick+1);
            if(tick==duration){if(entering)target.SetVisible(true);SetVisible(false);entering=false;}
            if(!entering && !position.Empty){var p=position.Tick(tick);Move(p.X,p.Y);}
            MarkDirty();
        }
        public override void Draw(Graphics g)
        {
            if(snapshot is null)return;
            if(!alpha.Empty){g.SetColor(new Color(255,255,255,(int)(alpha.Tick(tick)*255f)));g.SetColorizeImages(true);}
            if(entering && !position.Empty){var p=position.Tick(tick);g.DrawImage(snapshot,p.X-mX,p.Y-mY);}
            else g.DrawImage(snapshot,0,0);
        }
        public override void Dispose(){snapshot?.Dispose();snapshot=null;base.Dispose();}
    }
}
