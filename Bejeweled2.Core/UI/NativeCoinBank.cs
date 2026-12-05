using System.Globalization;

namespace Sexy;

public sealed record NativeCoinBankLayoutCalls(Action<NativeSourceRect> Resize,NativeUiWidget? AddButton,
    Func<uint,NativePoint> ImageSize,Func<bool> CostAvailable);
public sealed record NativeCoinBankDrawCalls(BlitzBoardDrawCalls Graphics,Func<uint,int> FontHeight,
    Func<bool> CostAvailable,Func<int> AvailableCoins,Func<NativeSourceRect> AddButton);

// CoinBankWidget0xf8304. Base InterfaceControl motion is owned by its host;
// original scalar state, setters, layout, update and drawing stay here.
public sealed class NativeCoinBank
{
    public int Target,Displayed,Step,TargetCost,CostStep,DisplayedCost; // +10c..120.
    public bool HasAddButton,Cheating,ShowCost; // pointer124 / bytes135,136.
    public uint CurrencyImage=0x2f6178; // +12c IMAGE_BOOST_LARGE_COIN.
    public int Direction,UiState; // +138/+13c.
    public NativeSourceRect Bounds;
    public NativeCoinBank(int coins,bool addButton,bool showCost)
    {Target=coins;Displayed=coins;HasAddButton=addButton;ShowCost=showCost;}
    // SetCost0xf7eec / AddCost0xf7f04 and SetBalance0xf7f3c. Preserve the
    // target's zero steps for small deltas and INT_MIN absolute-value wrap.
    public void SetCost(int value){CostStep=0;TargetCost=value;DisplayedCost=value;}
    public void AddCost(int value)
    {int magnitude=value<0?unchecked(-value):value;CostStep=Divide(magnitude,35);TargetCost=unchecked(TargetCost+value);}
    public void SetBalance(int value,bool immediate)
    {
        if(immediate)Displayed=value;
        else {int delta=unchecked(value-Displayed);if(delta<0)delta=unchecked(-delta);Step=Divide(delta,37);}
        Target=value;
    }
    private static int Divide(int value,int shift)=>unchecked((int)(((long)value*0x51eb851fL)>>shift)-(value>>31));
    // Own Update0xf7fb8 follows original InterfaceControl::Update0x5c1a0.
    public void Update()
    {
        Displayed=Approach(Displayed,Target,Step);if(ShowCost)DisplayedCost=Approach(DisplayedCost,TargetCost,CostStep);
    }
    private static int Approach(int current,int target,int step)
    {
        if(current<target){int next=unchecked(current+step);return target<next?target:next;}
        if(target<current){int next=unchecked(current-step);return next<target?target:next;}
        return current;
    }
    // Complete SetupForState0xf8310. Locals omitted in the decompiler's
    // Resize calls are the actual ARM stack height arguments.
    public void Layout(int state,int direction,NativeCoinBankLayoutCalls c)
    {
        Direction=direction;UiState=state;var strip=c.ImageSize(0x2f6074);
        if(direction!=0)
        {
            if(state is 18 or 19){Resize(325,55,150,strip.Y*2);MoveAdd(75-(c.ImageSize(0x2f60a8).X>>1),26);}
            else if(state is 27 or 28)Resize(165,273,150,strip.Y);
            else if(state==32)
            {bool cost=c.CostAvailable();Resize(325,55,150,strip.Y*(cost?3:2));MoveAdd(75-(c.ImageSize(0x2f60a8).X>>1),strip.Y*(cost?2:1)-4);}
        }
        else
        {
            if(state is 18 or 19){Resize(0,320,strip.X,strip.Y-2);MoveAdd(0,-1);}
            else if(state is 27 or 28)Resize(0,355,strip.X,strip.Y-2);
            else if(state==32){Resize(0,320,strip.X,strip.Y-2);MoveAdd(0,-2);}
        }
        void Resize(int x,int y,int w,int h){Bounds=new(x,y,w,h);c.Resize(Bounds);}
        void MoveAdd(int x,int y){(c.AddButton??throw new InvalidOperationException("Original coin layout requires its Add Coins child.")).Move(x,y);}
    }
    // Complete Draw0xf8890. Fonts are all the original FONT_TINY_TEXT;
    // balance/cost rounding and even the extra background tile are retained.
    public void Draw(float opacity,NativeCoinBankDrawCalls calls)
    {
        var c=calls.Graphics;const uint strip=0x2f6074,font=0x2f6330;
        int alpha=unchecked((int)(opacity*255f));c.Colorize(true);
        if(HasAddButton)
        {
            c.Color(new(255,255,255,alpha));c.Image(strip,0,0);var size=c.ImageSize(strip);
            if(size.Y<Bounds.Height){c.Image(strip,0,size.Y);c.Image(strip,0,unchecked(size.Y*2));}
            else if(size.X<Bounds.Width){c.Image(strip,0,size.Y);c.Image(strip,unchecked(size.Y*2),size.Y);}
        }
        string text=Cheating?"CHEATING":Group(Displayed);var coin=c.ImageSize(CurrencyImage);
        int group=unchecked(coin.X+(coin.X>>1)+c.MeasureText(font,text)),x=0,y;
        if(Direction!=0)
        {y=ShowCost&&calls.CostAvailable()?c.ImageSize(strip).Y:4;x=unchecked((Bounds.Width>>1)-(group>>1));}
        else
        {
            y=2;
            if(UiState is 18 or 19 or 32)x=unchecked(Bounds.Width-group-5);
            else if(UiState is 27 or 28)x=unchecked((Bounds.Width>>1)-(group>>1));
        }
        c.Font(font);c.Color(new(255,255,0,alpha));c.Image(CurrencyImage,x,y);
        if(Direction==1)x=unchecked((Bounds.Width>>1)-((coin.X+(coin.X>>1)+c.MeasureText(font,text))>>1));
        c.Text(text,unchecked(coin.X+(coin.X>>1)+x),unchecked(calls.FontHeight(font)+y));
        if(ShowCost&&calls.CostAvailable())
        {
            c.Color(calls.AvailableCoins()<DisplayedCost?new(255,0,0,alpha):new(255,255,0,alpha));
            string cost="Total Cost:  "+Group(DisplayedCost);c.Font(font);
            if(Direction==1)c.Text(cost,unchecked((Bounds.Width>>1)-(c.MeasureText(font,cost)>>1)),unchecked(calls.FontHeight(font)+3));
            else
            {
                var add=calls.AddButton();int edge=unchecked(add.X+add.Width),half=unchecked(x-edge)>>1;
                c.Text(cost,unchecked(half+edge-(c.MeasureText(font,cost)>>1)),unchecked(calls.FontHeight(font)+3));
            }
        }
        c.Colorize(false);
    }
    private static string Group(int value)=>value<0?"":value.ToString("N0",CultureInfo.InvariantCulture);
}
