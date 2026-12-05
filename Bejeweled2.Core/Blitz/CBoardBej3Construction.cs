namespace Sexy;

// Native child construction requests. Actual widget ownership belongs to the
// host; retain original constructor identity, allocation size and arguments.
public sealed record BlitzChildConstruction(uint Constructor,int AllocationSize,int ListenerOffset=0,
    int Id=0,int CellX=0,int CellY=0,uint Image=0,uint SelectedImage=0,
    uint Font=0,string Text="",bool FinalFlag=false);
public sealed record BlitzBoardConstructionCalls(Action<CBoardBej3State> ConstructInterface,
    Func<uint> Milliseconds,BlitzRoundAccountCalls Account,Func<NativePoint> AppSize,Func<int?> AppUpdateCount,
    object? AppLeaderboardWidget,Func<object,object?> CastLeaderboard,
    Func<BlitzChildConstruction,object> CreateChild,Action<object,NativeSourceRect> ResizeChild,
    Action<object> AddChild,Action<object,NativeSourceRect,int,int> ConfigureText,
    uint BlitzFlags,Action<uint> PlaySample);

public sealed partial class CBoardBej3State
{
    public MTRand? Random {get;private set;} // Native embedded MT +0x338.
    public object? LeaderboardWidget {get;private set;} // +0x1630, cast result.
    private readonly Dictionary<int,object> children=[];
    private Func<int?>? curveClock;
    public object? ChildAt(int offset)=>children.GetValueOrDefault(offset);

    // Complete successful CBoardBej3 ctor0x9b638. Base InterfaceControl/widget
    // construction and actual UI/account ownership are required host services.
    // Reset, curves, local MT, refill and inferno use translated native logic.
    public static CBoardBej3State CreateNativeBoard(BlitzBoardConstructionCalls calls)
    {
        var board=new CBoardBej3State();board.ConstructNative(calls);return board;
    }
    private void ConstructNative(BlitzBoardConstructionCalls calls)
    {
        curveClock=calls.AppUpdateCount;Pieces.GetAppUpdateCount=calls.AppUpdateCount;ConstructBoardBase(calls.ConstructInterface);
        // Native vtables, map headers/self links and runtime vector pointers
        // are represented by managed ownership rather than ARM addresses.
        Zero(0x324,0x328,0x334);Random=new MTRand();
        Zero(0xd00,0xd04,0xd08,0xd0c,0xd10,0xd14,0xd1c,0xd20,0xd18,0xd24,0xd28,0xd2c);
        ConstructCurve(0xdcc);ConstructCurve(0xe3c);Zero(0xeb4,0xeb8,0xebc);
        ConstructCurve(0xed8);ConstructCurve(0xf44);ConstructCurve(0xfd8);Zero(0x1068,0x106c,0x1064);
        ConstructCurve(0x10bc);Zero(0x11c8,0x11cc,0x11c4);
        ConstructCurve(0x11e0);ConstructCurve(0x124c);ConstructCurve(0x12b8);ConstructCurve(0x1324);ConstructCurve(0x1390);
        Zero(0x1414,0x1418,0x141c,0x1420,0x1424,0x1428,0x1434,0x1438,0x143c,0x1444,0x1448,0x1454);
        ConstructCurve(0x159c);Zero(0x1624,0x1628,0x162c);
        Array.Clear(Grid);
        LeaderboardWidget=calls.AppLeaderboardWidget is {} widget?calls.CastLeaderboard(widget):null;
        Int(0x1dc,1);Random.SRand(calls.Milliseconds());
        for(int i=0;i<20;i++)Int(0xd30+i*4,0);
        Int(0x1d4,1);Byte(0x34,1);Int(0x1d8,0);Zero(0xd80,0xd84,0xcfc);Byte(0x35,0);
        ResetRound(calls.Account);
        Byte(0x10a4,0);Zero(0x10a8,0x10ac);
        Byte(0xeb0,0);Byte(0x1084,0);Byte(0x104c,0);Byte(0x1078,0);Byte(0xda8,0);
        Zero(0x107c,0x1080);Byte(0x108c,0);Byte(0x108d,1);Int(0x1bc,80);

        object points=Create(0x1070,new(0xac864,0x90)); // PointsManager RTTI.
        var size=calls.AppSize();calls.ResizeChild(points,new(0,0,size.X,size.Y));calls.AddChild(points);
        Zero(0x10b4,0x10b0);
        object hint=Create(0xf4,new(0x588a4,0x1e0,0x94,1,Image:0x2f6200,SelectedImage:0x2f61fc,Text:"HINT"));
        calls.AddChild(hint);
        object menu=Create(0xf0,new(0x588a4,0x1e0,0x94,0,Image:0x2f6200,SelectedImage:0x2f61fc,Text:"MENU"));
        calls.AddChild(menu);
        object timer=Create(0xfc,new(0x45cf0,0x130,Font:0x2f632c));
        calls.ConfigureText(timer,new(7,0,0,0),0,0);calls.AddChild(timer);
        object proxy=calls.CreateChild(new(0x198468,0x7c,0x9c));calls.AddChild(proxy); // ProxyWidget RTTI.
        Int(0x1408,0);
        // EffectsManager ctor receives this board; the host construction
        // callback owns that association, as it does the child listeners.
        object effects=Create(0x1074,new(0xaed2c,0xc0));
        size=calls.AppSize();calls.ResizeChild(effects,new(0,0,size.X,size.Y));calls.AddChild(effects);
        Int(0x38,Int(0x38)|2);Byte(0x10b8,0);
        FillInBlanks(false,Random,calls.BlitzFlags,calls.PlaySample);
        ResolveInfernoSwaps(Random,calls.PlaySample);
        size=calls.AppSize();int portrait=size.Y<size.X?0:1;Int(0x1410,portrait);Int(0x140c,portrait);

        object Create(int offset,BlitzChildConstruction request)
        {object child=calls.CreateChild(request);children.Add(offset,child);return child;}
    }

    // Board ctor0x12838: InterfaceControl ctor0x46320 remains a framework
    // service; the original board fields/defaults and trig init follow here.
    private void ConstructBoardBase(Action<CBoardBej3State> constructInterface)
    {
        constructInterface(this);
        for(int offset=0xf0;offset<=0x11c;offset+=4)Int(offset,0);
        Zero(0x120,0x124,0x128,0x12c,0x130,0x134);ConstructCurve(0x144);
        Byte(0x140,1);Int(0x13c,-1);Byte(0x138,0);Int(0xb4,0);Byte(0xa4,0);Zero(0xa8,0xb0,0xbc);
        Byte(0xc4,0);Byte(0xc5,0);Zero(0xcc,0xd0,0xd4,0xd8,0xdc);Byte(0xe8,0);Byte(0x1b0,0);
        Int(0x1c4,0);Byte(0x1c8,0);Zero(0x1cc,0xe0);
        Byte(0xac,0); // CBoardBej3 is created for native app mode9, never Puzzle5.
        Int(0xe4,180);Float(0x1b4,1);Float(0x1b8,1);Int(0x1bc,80);Int(0x1c0,300);
        _=NativeBoardTrig.Sin(0); // Native process-wide4096-entry initialization.
    }
    private void ConstructCurve(int offset)
    {
        // CurvedVal ctor0x19248 writes all defined fields but leaves padding
        // bytes+0x5a/+0x5b unchanged. Fresh board allocation starts zero.
        for(int i=0;i<0x6c;i++)if(i!=0x5a&&i!=0x5b)Byte(offset+i,0);
        var curve=CurveAt(offset);curve.OutMax=1;curve.InMax=1;curve.GetAppUpdateCount=curveClock;
    }
}
