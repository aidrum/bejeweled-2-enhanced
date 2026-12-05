namespace Sexy;

// Raw manager/point ownership views. Native lifecycle/traversal lives in
// BlitzPointsManager.cs; Pause0xabf54 preserves the original raw byte.
public sealed partial class BlitzPointsManagerState
{
    private readonly Dictionary<CEffectState,BlitzPointData> pointData=[];
    public CEffectState Storage {get;}=new(0x90);
    public List<CEffectState> Points {get;}=[];
    public BlitzPointData Data(CEffectState storage)
    {if(!pointData.TryGetValue(storage,out var value)){value=new(storage);pointData.Add(storage,value);}return value;}
    public void Add(BlitzPointData point){pointData[point.Storage]=point;Points.Add(point.Storage);} //0xac75c ownership.
    public void Pause(byte paused,float alpha)
    {Storage.Byte(0x84,paused);foreach(var point in Points)point.Float(0x190,alpha);}
}
public sealed class BlitzDoUpdateCalls
{
    public required Func<NativePoint> AppSize {get;init;}
    public required Func<bool> HasTransitionOverlay {get;init;}
    public required Action<NativeSourceRect> ResizeTransitionOverlay {get;init;}
    public required Action MarkDirty {get;init;}
    public required Action<uint> PlaySample {get;init;}
    public required Action<string,int> StretchText {get;init;}
    public required Func<int,bool> HasDialog {get;init;}
    public required Func<NativePoint?> MousePosition {get;init;}
    public required Action<int,int> MouseDrag {get;init;}
    public required Action<CPieceBej3State,int,int,byte,byte> TrySwap {get;init;}
    public required Action UpdateInterface {get;init;}
    public required Func<bool> HasLeaderboardWidget {get;init;}
    public required Action<int> SetLeaderboardBackdrop {get;init;}
    public required Action PrepareBackdrops {get;init;}
    public required Action ProcessBackdrops {get;init;}
    public required Action UpdateGame {get;init;}
}

public sealed partial class CBoardBej3State
{
    public CPieceBej3State? SelectedPiece {get;set;} // +0x1404.
    public BlitzPointsManagerState PointsManager {get;}=new(); // +0x1070 view.
    public List<CEffectState> QueuedMoves {get;}=[]; // +0xd18, stride0x14.
    // Actual BSS colors0x33cc0c, initialized by0x9088 ->0xbe1c. Do not read
    // their virtual addresses as file offsets or borrow Live's later palette.
    private static readonly NativeColor[] HyperColors=[new(255,255,0),new(255,255,255),new(0,128,255),
        new(255,0,0),new(255,0,255),new(255,128,0),new(0,255,0)];
    public double Double(int offset)=>data.Double(offset);
    public void Double(int offset,double value)=>data.Double(offset,value);

    public void DoUpdate(NativePlayerStatistics profile,BlitzDoUpdateCalls calls)=>
        DoUpdate(NativeRandomSources.Process.Global,profile,calls);

    // InterfaceWidget::Update0x46244 ->0x169d44 ->0x16aec4. The application's
    // retirement request0x363dc remains an ownership/screen-flow service.
    public void UpdateInterfaceNative(Action retire)
    {Tick=unchecked(Tick+1);if(Int(0x8c)==Tick)retire();}

    // Bind the real translated outer/body pair, retaining separate local and
    // process-global MT ownership. Points geometry is a native field write.
    public void Update(BlitzProcessState process,NativePlayerStatistics profile,BlitzDoUpdateCalls calls)=>
        Update(process,Random??throw new InvalidOperationException("Run the native board constructor before updating."),
            NativeRandomSources.Process.Global,profile,calls);
    public void Update(BlitzProcessState process,MTRand local,MTRand global,NativePlayerStatistics profile,BlitzDoUpdateCalls calls)=>
        Update(process,local,new(calls.AppSize,(x,y)=>{PointsManager.Storage.Int(0x88,x);PointsManager.Storage.Int(0x8c,y);},
            ()=>DoUpdate(global,profile,calls)));

    // Complete successful DoUpdate0xa721c. Actual curves/global MT, point
    // alpha/pause, hover/selection, queued dispatch, interpolation and profile
    // writes execute here. Framework/UI/TrySwap/UpdateGame remain required
    // boundaries until their translated routines/hosts are connected.
    public void DoUpdate(MTRand global,NativePlayerStatistics profile,BlitzDoUpdateCalls calls)
    {
        if(Int(0xb8) is 0 or 2)
        {
            // Original FocusPaused0x3607c returns0 unconditionally.
            Byte(0x1158,1);var curve=CurveAt(0x144);bool active=curve.IncInVal(.015d);double output=curve.GetOutVal();
            if(calls.HasTransitionOverlay())
            {var size=calls.AppSize();calls.ResizeTransitionOverlay(new(unchecked(-SignedDoubleWord(output)),0,size.X,size.Y));}
            // Virtual+0x1a4 ->0x889d0 is an empty bx lr.
            if(Int(0xb8)==2)
            {
                Byte(0x1078,1);
                if(Float(0x1b8)!=0f){float fade=Float(0x1b8)-.05f;Float(0x1b8,fade<0f?0f:fade);calls.MarkDirty();}
                PointsManager.Pause(1,Float(0x1b8));
            }
            else
            {
                Byte(0x1078,0);
                if(Float(0x1b8)<1f){float fade=Float(0x1b8)+.05f;Float(0x1b8,fade>1f?1f:fade);calls.MarkDirty();}
                PointsManager.Pause(0,Float(0x1b8));
            }
            if(!active)
            {if(Int(0xb8)==0){Int(0xb8,1);Byte(0x1158,0);}else{Int(0xb8,3);Byte(0x1158,1);}}
        }

        if(!(Float(0xe0)<=.25f))Byte(0x1b0,0); // Original BHI also takes unordered.
        else
        {
            Byte(0x1b0,(byte)(((Tick/8)^1)&1));
            if(Int(0x156c)==0&&Int(0xb8)==1)
            {
                calls.PlaySample(0x2f6420); // SOUND_WARNING.
                float warning=.25f-Float(0xe0);warning*= -4f;warning+=1f;warning*=100f;
                int ticks=SignedFloatWord(warning);Int(0x156c,ticks>50?ticks:50);
            }
            if(Int(0x156c)!=0&&Byte(0x11d4)==0)Int(0x156c,unchecked(Int(0x156c)-1));
        }
        Int(0x1bc,unchecked(Int(0x1bc)-1));
        if(Int(0x1bc)==0){calls.PlaySample(0x2f63e0);calls.StretchText("1:00",80);}
        Int(0x1c0,unchecked(Int(0x1c0)-1));
        if(Int(0x1c0)==0){calls.PlaySample(0x2f63ac);calls.StretchText("GO!",0);}
        if(Byte(0x1c8)==0)
        {int value=unchecked((int)global.Next());if(value%6000==0&&Byte(0x11d4)==0){Byte(0x1c8,1);Float(0x1cc,0);}}
        else
        {float sun=Float(0x1cc)+.02f;Float(0x1cc,sun);if(sun>1f)Byte(0x1c8,0);calls.MarkDirty();}

        if(Byte(0x1078)!=0||calls.HasDialog(1)||calls.HasDialog(23))
        {
            // Unlike Live, iOS adds the constant once; it does not double
            // the previous board-hide percentage.
            float hide=Float(0x107c)+.035f;Float(0x107c,hide<1f?hide:1f);
            if(Byte(0x1078)!=0){float pause=Float(0x1080)+.035f;Float(0x1080,pause<1f?pause:1f);}
            return;
        }
        float visible=Float(0x107c)-.075f;Float(0x107c,visible<=0f?0f:visible);
        float pausePct=Float(0x1080)-.075f;Float(0x1080,pausePct>0f?pausePct:0f);
        if(SelectedPiece is not null&&(Tick&7)==0)
        {calls.MarkDirty();Int(0x1c4,unchecked(Int(0x1c4)+1));}
        if(Byte(0x10a4)!=0&&SelectedPiece is not null)
        {var mouse=calls.MousePosition()??throw new InvalidOperationException("Native drag requires a widget manager.");calls.MouseDrag(mouse.X,mouse.Y);}
        var hovered=HoveredPiece(calls.MousePosition());
        if(SelectedPiece?.HasDetonatorOrScramble()==true)SelectedPiece=null;
        var selected=SelectedPiece;
        bool highlight=false;
        if(hovered is not null&&selected is not null&&hovered.Color>=0&&hovered.Color<=6&&selected.IsFlagSet(2))
        {
            int col=unchecked(hovered.Col-selected.Col),row=unchecked(hovered.Row-selected.Row);
            int absCol=unchecked((col^(col>>31))-(col>>31));if(row<0)row=unchecked(-row);
            highlight=unchecked(absCol+row)==1;
        }
        if(highlight)
        {
            float alpha=(float)((double)Float(0x1090)+.01d);Float(0x1090,alpha>1f?1f:alpha);
            var color=HyperColors[hovered!.Color];
            Float(0x1094,Float(0x1094)+((float)color.R-Float(0x1094))/20f);
            Float(0x1098,Float(0x1098)+((float)color.G-Float(0x1098))/20f);
            Float(0x109c,Float(0x109c)+((float)color.B-Float(0x109c))/20f);
        }
        else {float alpha=(float)((double)Float(0x1090)-.01d);Float(0x1090,alpha<0f?0f:alpha);}

        for(int i=0;i<QueuedMoves.Count;i++)
        {
            var move=QueuedMoves[i];if(move.Int(0)>Tick)continue;
            if(move.Int(0)==Tick&&Pieces.Find(move.Int(4)) is {} piece)
                calls.TrySwap(piece,move.Int(8),move.Int(12),move.Byte(16),move.Byte(17));
            int oldest=MoveData.Count==0?unchecked(Tick-1):MoveData[0].Int(0);
            if(move.Int(0)<oldest){QueuedMoves.RemoveAt(i);i--;}
        }
        double bulge=Double(0x1608);
        if(Byte(0x1598)!=0){bulge+=.028d;Double(0x1608,bulge<4d?bulge:4d);}
        else if(Byte(0xda8)==0||Int(0xd94)==0){bulge-=.028d;Double(0x1608,bulge<=0d?0d:bulge);}
        bulge=Double(0x1608);CurveAt(0x159c).SetInVal(bulge<1d?bulge:1d);
        calls.UpdateInterface();
        if(Byte(0x140)!=0)
        {
            int backdrop=unchecked((int)global.Next())%BackdropCount+12;Int(0x13c,backdrop);
            if(calls.HasLeaderboardWidget())calls.SetLeaderboardBackdrop(backdrop);
            calls.PrepareBackdrops();calls.ProcessBackdrops();Byte(0x140,0);
        }
        if((Tick&3)==0)
        {
            int current=Int(0xd88),target=Score;
            if(current<target)
            {float delta=(float)unchecked(target-current)*.2f;delta+=1f;Int(0xd88,SignedFloatWord((float)current+delta));}
            else if(current>target)
            {float delta=(float)unchecked(target-current)*.2f;delta-=1f;Int(0xd88,SignedFloatWord((float)current+delta));}
            current=Int(0x1058);target=Int(0x105c);
            if(current<target)
            {
                float delta=(float)unchecked(target-current)*.5f;delta+=1f;int value=SignedFloatWord((float)current+delta);Int(0x1058,value);
                if(value>=target){Int(0x1058,target);Byte(0x1598,0);}
            }
        }
        calls.UpdateGame();
        profile.FieldA0=unchecked(profile.FieldA0+1);var appSize=calls.AppSize();
        if(appSize.Y<appSize.X)profile.FieldA8=unchecked(profile.FieldA8+1);
        else profile.FieldA4=unchecked(profile.FieldA4+1);
    }
    private CPieceBej3State? HoveredPiece(NativePoint? mouse)
    {
        if(mouse is not {} point)return null;float x=point.X,y=point.Y;
        foreach(var piece in Grid)
            if(piece is not null&&piece.X<=x&&piece.Y<=y&&x<piece.X+40f&&y<piece.Y+40f)return piece;
        return null;
    }
    private static int SignedDoubleWord(double value)
    {
        if(double.IsNaN(value))return 0;if(value>=2147483648d)return int.MaxValue;if(value<=-2147483648d)return int.MinValue;
        return unchecked((int)value);
    }
}
