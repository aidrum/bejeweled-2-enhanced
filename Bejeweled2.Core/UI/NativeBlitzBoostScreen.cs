namespace Sexy;

public sealed record NativeBlitzBoostLayoutCalls(Action<bool> Visible,Action<int,int> Resize,Func<int,NativeUiWidget> Child,
    Action<int,int> SelectorLayout,Action<int,int> CoinLayout);
public sealed record NativeBlitzBoostMotionCalls(Action<int,int,float,float> Slide,Action<int,float,float> Fade,
    Action<float> Duration,Action<int> Description,Action ClearDescription,Action<bool> MessageVisible);

// Original BoostScreen ctor0xe831c; field names are inferred from callers.
public sealed class NativeBlitzBoostScreen
{
    public int DescriptionIndex,DescriptionCountdown=500,LoadingCountdown=50,LoadingIndex,AccountState;
    public bool BoostsEnabled; // +124, original account listener0xe7d50.
    // be188 state0 / invalid session, UTF32 literal0x2ad35c.
    public const string OfflineMessage="A Facebook connection is required to post scores with friends or use Boosts.\nPlease return to the leaderboard to log in to Facebook.";
    public NativeKeyInterpolator<float> Alpha {get;}=NativeKeyInterpolators.Float(); // +c4.
    public static readonly string[] Descriptions=[ // Native UTF32 pointer table0x2d80b0.
        "Choose this Boost to begin the game with a random special gem",
        "Choose this Boost to detonate all special gems once per game",
        "This Boost lets you scramble the board and guarantee a match twice per game",
        "Choose this Boost to make your game last an extra 5 seconds",
        "Choosing this Boost gives you an X2 multiplier at the start of the game"];
    // Complete layout0xe81dc: direction0 is portrait, all others landscape.
    public static void Layout(int state,int role,int direction,int width,int height,NativeBlitzBoostLayoutCalls c)
    {
        c.Visible(true);c.Resize(width,height);c.SelectorLayout(state,direction);c.CoinLayout(state,direction);
        bool portrait=direction==0;
        c.Child(0xa8).Move(portrait?85:323,portrait?395:170);
        c.Child(0xac).Move(portrait?0:320,portrait?436:277);
        c.Child(0xb0).Move(portrait?260:420,portrait?436:277);
        var selector=c.Child(0xb8).Rect;var message=c.Child(0xc0);
        message.Move(selector.X+(selector.Width>>1)-(message.Rect.Width>>1),(selector.Height>>1)-(message.Rect.Height>>1));
        c.Child(0xbc).Move(13,252);
    }
    // Complete entrance0xe9964, exit0xe80f0. Compound children own their
    // respective slide/fade propagation; ids are actual object field offsets.
    public void Enter(int direction,NativeBlitzBoostMotionCalls c)
    {
        if(direction==0)
        {
            c.Slide(0xa8,3,0,.4f);c.Slide(0xac,1,0,.4f);c.Slide(0xb0,0,0,.4f);
            c.Slide(0xb4,2,0,.4f);c.Slide(0xb8,2,.1f,.4f);c.Slide(0xbc,2,.1f,.4f);
        }
        else
        {
            c.Slide(0xa8,0,0,.5f);c.Slide(0xac,3,0,.5f);c.Slide(0xb0,3,0,.5f);
            c.Slide(0xb4,0,0,.5f);c.Slide(0xb8,2,0,.5f);c.Slide(0xbc,2,0,.5f);
        }
        Alpha.SetKey(0,0,false,true);Alpha.SetKey(50,1,false,true);c.Duration(.6f);c.Description(DescriptionIndex);
    }
    public void Exit(NativeBlitzBoostMotionCalls c)
    {
        foreach(int id in new[]{0xa8,0xac,0xb0,0xb4,0xb8,0xbc})c.Fade(id,0,.5f);
        c.ClearDescription();c.MessageVisible(false);Alpha.SetKey(0,1,false,true);Alpha.SetKey(50,0,false,true);c.Duration(.5f);
    }
    // Own update0xe9cf4 after InterfaceWidget.Update. Post-decrement tests
    // are intentional; description rotates on update501, not500.
    public void Update(Action<int> description,Action<int> highlight,Action<int> loadingMessage)
    {
        int before=DescriptionCountdown;DescriptionCountdown=unchecked(before-1);
        if(before<1){DescriptionCountdown=500;DescriptionIndex=DescriptionIndex<4?DescriptionIndex+1:0;description(DescriptionIndex);highlight(DescriptionIndex);}
        before=LoadingCountdown;LoadingCountdown=unchecked(before-1);
        if(before<1&&AccountState==1){LoadingCountdown=50;LoadingIndex=LoadingIndex<2?LoadingIndex+1:0;loadingMessage(LoadingIndex);}
    }
    // State0 portion of ButtonDepress0xea33c; boost purchases are guarded by
    // +124 && +120==4 and therefore do not run in the original offline path.
    public void OfflineButton(int id,bool disabled,Action ResetCost,Action<int> state,Action StartBoard,Action<int> accountButton)
    {
        if(disabled)return;
        if(BoostsEnabled&&AccountState==4)throw new NotSupportedException("Connected boost purchase/selection requires its native branch.");
        switch(id){case 9:ResetCost();StartBoard();break;case 10:state(18);break;case 11:state(33);break;case 12:accountButton(9);break;}
    }
    // Original Draw0xe7e6c. Alpha is sampled during Draw, not own Update.
    public void Draw(uint role,int elapsed,BlitzBoardDrawCalls c,Action drawBase,Action<int> drawBackdrop)
    {
        c.Colorize(true);drawBase();if(role!=0){int alpha=Alpha.Empty?255:(int)(Alpha.Tick(elapsed)*255f);c.Color(new(255,255,255,alpha));drawBackdrop(alpha);}c.Colorize(false);
    }
    // Uncharged/offline constructor path of card Draw0x57538. Later owned/
    // purchased-charge states are separate; callers must enforce this scope.
    public static void DrawUnchargedCard(int index,float opacity,bool pressed,BlitzBoardDrawCalls c,Func<int>? price=null)
    {
        c.Colorize(true);int cost=price?.Invoke()??0;
        c.Color(new(255,255,255,(int)((opacity*255f)*(pressed?.5f:1f))));c.Image(0x2f6124,0,0);
        c.Font(0x2f6330);c.Image(NativeAtlasImageIds.Global(0x27e7+index),6,6);
        // Native0x57538's price branch uses grouped digits0x10ca14; a zero
        // price displays literal2a98e0 "---", while a negative formats empty.
        string label=cost==0?"---":cost<0?"":cost.ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
        c.Color(new(255,255,0,(int)(opacity*255f)));c.Text(label,5,64);c.Colorize(false);
    }

    // Buy Draw0x57538/sell Draw0x56d60: price at zero, remaining charges
    // during use, and the full reservation's price on the selected slot.
    public static void DrawCard(int index,float charges,int price,float opacity,bool pressed,bool available,BlitzBoardDrawCalls c,bool slot=false)
    {
        if(index<0)return;
        int alpha=(int)(opacity*255f*(pressed?.5f:1f));c.Colorize(true);c.Color(new(255,255,255,alpha));
        if(!slot)c.Image(0x2f6124,0,0);
        int x=slot?0:6,y=x;
        uint empty=c.ImageById((slot?0x27f8:available?0x27e7:0x27dd)+index),full=c.ImageById((slot?0x27f3:0x27e2)+index);
        c.Image(empty,x,y);
        if(charges>0)
        {
            var size=c.ImageSize(full);int h=(int)(charges/3f*size.Y);
            c.Region(full,x,y+size.Y-h,new(0,size.Y-h,size.X,h));
        }
        c.Font(0x2f6330);c.Color(charges>0?new(0,255,0,alpha):available?new(255,255,0,alpha):new(128,128,128,alpha));
        string cost=price==0?"---":price<0?"":price.ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
        string label=charges is >0 and <3?$"{(int)charges} LEFT":slot||charges==0?cost:"";
        c.Text(label,slot&&charges is >0 and <3?8:5,slot?69:64);c.Colorize(false);
    }
}
