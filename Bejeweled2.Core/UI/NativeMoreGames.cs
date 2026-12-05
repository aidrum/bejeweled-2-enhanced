namespace Sexy;

public sealed record NativeMoreGamesLayoutCalls(Action<bool> Visible,Action<int,int> Resize,
    NativeUiWidget Text,NativeUiWidget Back,NativeUiWidget Scroll,NativeUiWidget List,Func<int> FontHeight,
    Action<int,int,int,int> ScrollInsets,Action<bool> Overlays,Action ScrollToMin,
    Action<bool,int,int> Overlay,Action<NativeColor> Background,Action<bool> FillBackground,
    Action ComposeText,Action<int,int,int,int> IndicatorInsets,Action FlashIndicators);
public sealed record NativeMoreGamesTransitionCalls(Action<int,int,float,float> Slide,
    Action<int,float,float> Fade,Action<float> Duration);

public static class NativeMoreGames
{
    // Complete MoreGamesDialog::SetupForState0x3f840. The original uses fixed
    // 320/480/338 dimensions in its portrait branch, even on an odd-sized host.
    public static void Layout(int width,int height,int direction,int topHeight,int bottomHeight,NativeMoreGamesLayoutCalls c)
    {
        c.Visible(true);c.Resize(width,height);
        if(direction==1)
        {
            c.Text.Resize(new(0,0,160,200));int h=c.Back.Rect.Height;
            c.Back.Resize(new(0,unchecked(240-h/2),160,h));
            c.Scroll.Resize(new(160,0,320,320));c.ScrollInsets(0,0,0,0);c.Overlays(false);
        }
        else
        {
            c.Text.Resize(new(0,0,width,unchecked(c.FontHeight()*3)));
            int h=c.Back.Rect.Height;c.Back.Resize(new(0,unchecked(480-h),320,h));
            var text=c.Text.Rect;c.Scroll.Resize(new(0,unchecked(text.Y+text.Height),320,338));
            c.ScrollInsets(0,topHeight,0,bottomHeight);c.ScrollToMin();
            c.Overlay(true,0,0);c.Overlay(false,0,unchecked(c.Scroll.Rect.Height-bottomHeight));
            c.Background(new(0,0,0,167));c.FillBackground(true);c.Overlays(true);
        }
        c.ComposeText();c.IndicatorInsets(2,2,4,2);c.FlashIndicators();
        var list=c.List.Rect;c.List.Resize(new(list.X,list.Y,c.Scroll.Rect.Width,list.Height));
    }
    // Complete 0x3f780 / 0x3f72c. id0=text,1=scroller,2=back.
    public static void Enter(int direction,NativeMoreGamesTransitionCalls c)
    {c.Slide(0,direction==1?1:2,0,.5f);c.Slide(1,0,0,.5f);c.Slide(2,direction==1?1:3,0,.5f);c.Duration(.5f);}
    public static void Exit(NativeMoreGamesTransitionCalls c)
    {c.Fade(0,0,.5f);c.Fade(1,0,.5f);c.Fade(2,0,.5f);c.Duration(.5f);}
    // 0x3f6fc. ButtonPress0x3f6a4/0x3f6cc requests SOUND_CLICK.
    public static void Button(int id,Action<int> state){if(id==1)state(2);}
    // 0x3fb80, keeping platform URL launching and music output separate.
    public static void OpenRow(int dialog,int row,NativeMoreGamesList list,Func<string,bool> open,Action<float> stop)
    {if(dialog==0 && open(list.Link(row)))stop(.2f);}
}

public sealed class NativeMoreGamesRow(int image,int imageWidth,int imageHeight,string link,NativeSourceRect frame)
{
    public readonly int Image=image,ImageWidth=imageWidth,ImageHeight=imageHeight;
    public readonly string Link=link;
    public NativeSourceRect Frame=frame;
}

// MoreGamesListWidget0x427a4. Graphics, string/vector ownership and image
// loading are services; row geometry, hit testing and request order are native.
public sealed class NativeMoreGamesList
{
    public readonly List<NativeMoreGamesRow> Rows=[];
    public int TapTarget=-1,Highlight=-1; // +0x98/+0x9c
    public NativeSourceRect Frame;
    public int DialogId;
    // Complete AddRow0x4291c + Resize0x42340.
    public void AddRow(int image,int imageWidth,int imageHeight,string link,int trayWidth,int trayHeight,Action<NativeSourceRect> resize)
    {
        int y=Rows.Count==0?0:unchecked(Rows[^1].Frame.Y+Rows[^1].Frame.Height);
        Rows.Add(new(image,imageWidth,imageHeight,link,new(0,y,trayWidth,trayHeight)));
        Resize(new(0,0,Frame.Width,unchecked(y+trayHeight)));resize(Frame);
    }
    public void Resize(NativeSourceRect frame)
    {Frame=frame;foreach(var row in Rows)row.Frame=row.Frame with {Width=frame.Width};}
    private static bool Contains(NativeSourceRect r,int x,int y)=>r.X<=x && x<unchecked(r.X+r.Width) && r.Y<=y && y<unchecked(r.Y+r.Height);
    // Complete TouchBegan0x42608; notification precedes the scan and includes
    // the previous target. Outside touches do not reset it in this function.
    public void Begin(float x,float y,Action<int,int> press)
    {press(DialogId,TapTarget);for(int i=0;i<Rows.Count;i++)if(Contains(Rows[i].Frame,(int)x,(int)y))TapTarget=Highlight=i;}
    public void Move(float x,float y) // 0x4245c
    {if(TapTarget>=0)Highlight=Contains(Rows[TapTarget].Frame,(int)x,(int)y)?TapTarget:-1;}
    public void End(float x,float y,Action<int,int> depress) // 0x423c0
    {if(TapTarget>=0 && Contains(Rows[TapTarget].Frame,(int)x,(int)y))depress(DialogId,TapTarget);Cancel();}
    public void Cancel(){TapTarget=-1;Highlight=-1;} // 0x42330
    public string Link(int index)=>Rows[index].Link; // 0x42390
    // Complete Draw0x424ec. -1=tray background; -2=tray overlay.
    public void Draw(Action<bool> colorize,Action<NativeColor> color,Action<int,int,int> image)
    {
        for(int i=0;i<Rows.Count;i++)
        {
            var row=Rows[i];var r=row.Frame;colorize(false);image(-1,r.X,r.Y);
            if(row.Image!=0)image(row.Image,unchecked(r.X+unchecked(r.Width-row.ImageWidth)/2),unchecked(r.Y+unchecked(r.Height-row.ImageHeight)/2));
            if(Highlight==i)colorize(false);else{color(new(255,255,255,127));colorize(true);}
            image(-2,r.X,r.Y);
        }
    }
}
