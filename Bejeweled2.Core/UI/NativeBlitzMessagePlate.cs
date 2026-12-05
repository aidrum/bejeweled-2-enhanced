namespace Sexy;

// MessagePlateWidget's original single-icon tip/alert path0xcd568,
// Reset0xcc778 and four-channel snapshot transition0xcc848/Update0xcc794.
// Score/medal composition0xcdf2c and its heading/coins Draw0xcd720 are also
// translated. Server notices and coin-award popups remain separate formats.
public sealed class NativeBlitzMessagePlate
{
    public uint Icon;
    public int RoundCoins; // +0x10c, LeaderboardWidget::SetRoundCoins0x46d94.
    public NativePoint IconPosition;
    public NativeSourceRect TextFrame;
    public NativeFancyText? Text;
    public uint Heading;
    public NativePoint HeadingPosition=new(15,16); // Initializer0x9f14 ->0x33d610.
    public NativePoint MedalPosition;
    public bool MedalVisible;
    public bool Initialized,Running;
    public int ElapsedInt;
    public float ElapsedFloat,OldAlpha,NewAlpha;
    public NativePoint OldPosition,NewPosition;
    private readonly NativeKeyInterpolator<float> oldAlpha=NativeKeyInterpolators.Float(),newAlpha=NativeKeyInterpolators.Float();
    private readonly NativeKeyInterpolator<NativePoint> oldPoint=NativeKeyInterpolators.Point(),newPoint=NativeKeyInterpolators.Point();
    public void Reset(){Initialized=false;Running=false;} //0xcc778.
    public void SetTip(uint image,string text,int width,int height,NativePoint iconSize,NativeFancyFont font,
        Action swapSnapshots,Action snapshot,Action<bool> childrenVisible)
    {
        Heading=0;MedalVisible=false;
        Icon=image;int inset=unchecked(height-iconSize.Y)/2;IconPosition=new(inset,inset);
        int x=unchecked(inset*2+iconSize.X);TextFrame=new(x,4,unchecked(width-x-10),unchecked(height-6));
        var composition=new NativeFancyText{Width=TextFrame.Width,Height=TextFrame.Height};composition.Clear();
        composition.Font=font;composition.Color=new(255,255,255,255);composition.Alignment=-1;
        composition.AddWrappedText(text,0);composition.NewLine(0);composition.ComposeFinish(2);Text=composition;
        BeginSnapshot(height,swapSnapshots,snapshot,childrenVisible);
    }
    // MessagePlateWidget::SetScore0xcdf2c. The image/font identities and
    // metrics are services; preserve original composition and integer layout.
    public void SetRoundSummary(int score,bool newHigh,int width,int height,NativePoint? medalSize,int headingHeight,
        NativeFancyFont scoreFont,NativeFancyFont pointsFont,Action swapSnapshots,Action snapshot,Action<bool> childrenVisible)
    {
        Icon=0;Heading=newHigh?0x2f5f04u:0x2f5ef8u;MedalVisible=medalSize.HasValue;
        if(medalSize is {} size)
        {int y=unchecked(height-size.Y)/2;MedalPosition=new(unchecked(width-size.X-y/2),y);}
        else MedalPosition=new(width,0);
        int x=HeadingPosition.X+4,yText=unchecked(HeadingPosition.Y+headingHeight-6);
        TextFrame=new(x,yText,unchecked(MedalPosition.X-x-10),unchecked(height-yText));
        var composition=new NativeFancyText{Width=TextFrame.Width,Height=TextFrame.Height};composition.Clear();
        composition.Font=scoreFont;composition.Color=new(255,255,255,255);composition.Alignment=-1;
        composition.AddText(score.ToString("N0",System.Globalization.CultureInfo.InvariantCulture));
        composition.Font=pointsFont;composition.AddText(" POINTS");composition.NewLine(0);composition.ComposeFinish(1);Text=composition;
        BeginSnapshot(height,swapSnapshots,snapshot,childrenVisible);
    }
    // Clear0xcd6c4 retains the same four-channel transport0xcc848.
    public void Clear(int height,Action swapSnapshots,Action snapshot,Action<bool> childrenVisible)
    {Icon=Heading=0;MedalVisible=false;Text=null;BeginSnapshot(height,swapSnapshots,snapshot,childrenVisible);}
    private void BeginSnapshot(int height,Action swapSnapshots,Action snapshot,Action<bool> childrenVisible)
    {
        // Native cc848 snapshots after composing and before clearing channels.
        swapSnapshots();Running=false;snapshot();
        if(Initialized)
        {
            oldAlpha.Clear();newAlpha.Clear();oldPoint.Clear();newPoint.Clear();
            oldAlpha.SetKey(0,1,false,true);oldAlpha.SetKey(40,0,false,true);
            oldPoint.SetKey(0,new(0,0),true,true);oldPoint.SetKey(40,new(0,unchecked(-(height/2))),false,true);
            newAlpha.SetKey(0,0,false,true);newAlpha.SetKey(40,1,false,true);
            newPoint.SetKey(0,new(0,height/2),false,true);newPoint.SetKey(40,new(0,0),true,true);
            Running=true;ElapsedInt=0;ElapsedFloat=0;childrenVisible(false);
        }
        Initialized=true;
    }
    public void Update(Action finished)
    {
        if(!Running)return;ElapsedInt=unchecked(ElapsedInt+1);
        // Timeline event0x28 invokes0xcc5a0 before final channel application.
        if(ElapsedInt>=40){Running=false;finished();ElapsedFloat=ElapsedInt;Apply();return;}
        ElapsedFloat+=1f;Apply();
    }
    private void Apply()
    {OldAlpha=oldAlpha.Tick(ElapsedFloat);NewAlpha=newAlpha.Tick(ElapsedFloat);OldPosition=oldPoint.Tick(ElapsedFloat);NewPosition=newPoint.Tick(ElapsedFloat);}
    // Single-icon branch of Draw0xcd720; framework traverses FancyText child.
    public void Draw(int width,int height,float opacity,bool suppressBackground,BlitzBoardDrawCalls c,
        Action<bool,NativePoint,int> snapshot,uint background=0x2f6038,int coinFontAscent=0)
    {
        c.Colorize(true);
        if(!suppressBackground)
        {
            c.Color(new(0,0,0,unchecked((int)(opacity*191f))));c.Fill(new(0,0,width,height));
            c.Color(new(255,255,255,unchecked((int)(opacity*255f))));c.Image(background,0,0);
        }
        if(!Running)
        {
            c.Color(new(255,255,255,unchecked((int)(opacity*255f))));if(Icon!=0)c.Image(Icon,IconPosition.X,IconPosition.Y);
            if(Heading!=0)
            {
                c.Image(Heading,HeadingPosition.X,HeadingPosition.Y);
                if(RoundCoins!=0)
                {
                    const uint font=0x2f6330,coin=0x2f6178;
                    c.Font(font);c.Color(new(255,255,0,unchecked((int)(opacity*255f))));
                    int widthHeading=c.ImageSize(Heading).X;
                    int x=unchecked((int)((float)widthHeading*1.03f)+HeadingPosition.X);
                    int y=unchecked((int)((float)widthHeading*.02f)+HeadingPosition.Y);
                    c.Image(coin,x,y);int coinWidth=c.ImageSize(coin).X;
                    c.Text(RoundCoins.ToString(System.Globalization.CultureInfo.InvariantCulture)+" Earned",
                        unchecked(x+coinWidth+(coinWidth>>3)),(int)((float)HeadingPosition.Y+(float)coinFontAscent*1.4f));
                }
            }
        }
        else
        {
            snapshot(false,OldPosition,unchecked((int)((OldAlpha*255f)*opacity)));
            snapshot(true,NewPosition,unchecked((int)((NewAlpha*255f)*opacity)));
        }
        c.Colorize(false);
    }
}
