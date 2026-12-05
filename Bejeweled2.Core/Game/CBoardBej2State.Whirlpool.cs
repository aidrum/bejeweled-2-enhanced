namespace Sexy;

// Managed identity/state for the original level-completion widget fields used
// by the board. Its display/animation implementation remains a UI dependency.
public class LevelCompleteWidgetState
{
    public bool Done; // +0x1aac
    public bool Loading; // +0x1a98
    public int State; // +0x1a9c
}
public sealed record BoardWhirlpoolCalls(Action RemoveWidget,Func<LevelCompleteWidgetState> CreateWidget,
    Action UpdateLevelImages,Action LoadBackdrop,Action PrepareNextLevel);

public sealed partial class CBoardBej2State
{
    public CEffectState WhirlpoolMesh {get;}=new(16*16*36); // +0xea8, nine words per vertex.
    public NativeCurveValue WhirlpoolCurve {get;}=new(){Ramp=2}; // Native +0x32b8 defaults, 0x85cf4.
    public LevelCompleteWidgetState? LevelCompleteWidget; // +0x3340
    public int NativeAppWidth=320,NativeAppHeight=480; // App +0x30/+0x34, layout inputs.
    public float WhirlpoolSpeed; // +0x32a8
    public int WhirlpoolSpinDelay,WhirlpoolRadiusDelay; // +0x32ac,+0x32b0
    public float WhirlpoolExpansion; // +0x32b4
    public double WhirlpoolCurveProgress; // +0x3324
    public bool Field332C,Field3490;
    public int LevelCompleteWidgetDelay; // +0x3334
    public int BackdropNumber=-1; // +0x13c
    public int BackdropCount=12; // Host background-pack policy; native default retained.
    public int Field345C;
    public float Field3470; // Native transition animation frame.
    public double Field3480,Field3488;

    // Original 0x0006ad74 region 0x0006aee8–0x0006b110, after native UI
    // cleanup/control-disable calls. Initial geometry and transition state only.
    public void InitializeLevelCompleteTransition()
    {
        Field3494=1f;
        for(int row=0;row<16;row++)for(int col=0;col<16;col++)
        {
            int at=(row*16+col)*36;float x=unchecked(col*NativeAppWidth)/15,y=unchecked(row*NativeAppHeight)/15;
            WhirlpoolMesh.Float(at,x);WhirlpoolMesh.Float(at+4,y);
            WhirlpoolMesh.Int(at+8,0);WhirlpoolMesh.Int(at+12,0);WhirlpoolMesh.Int(at+16,0);
            WhirlpoolMesh.Float(at+20,x/NativeAppWidth);WhirlpoolMesh.Float(at+24,y/NativeAppHeight);
            float dx=x-NativeAppWidth/2,dy=y-NativeAppHeight/2;
            WhirlpoolMesh.Float(at+28,(float)(Math.Atan2(dy,dx)+6.28318));WhirlpoolMesh.Float(at+32,MathF.Sqrt(dx*dx+dy*dy));
        }
        WhirlpoolSpeed=0;WhirlpoolSpinDelay=90;WhirlpoolRadiusDelay=80;LevelCompleteWidgetDelay=100;
        WhirlpoolCurveProgress=0;WhirlpoolCurve.SetInVal(0);WhirlpoolExpansion=1f;Field3490=false;
        TransitionImageAlpha=0;SelectedPiece=null;Field3470=0;Field3480=0;Field3488=0;GameState=9;Field332C=true;
        MatchVoiceTier=0;CascadeLines=0;CascadeScore=0;
    }

    // ARMv7 0x0006a8c4, complete board whirlpool update. Native curve/cache
    // and sine/cosine-table operations stay distinct from widget/image services.
    public void UpdateWhirlpool(BoardWhirlpoolCalls calls)
    {
        Field3494=Math.Max(Field3494-.015f,0f);
        bool advance=false;
        if(LevelCompleteWidget is {} widget)
        {
            if(widget.Done){advance=true;calls.RemoveWidget();LevelCompleteWidget=null;}
            else if(widget.Loading)
            {
                if(widget.State!=2)return;
                widget.State=3;calls.UpdateLevelImages();
                if(!PuzzleMode||CognitoMode)BackdropNumber=unchecked(BackdropNumber+1)%BackdropCount;
                else Field345C=unchecked(Field345C+1);
                calls.LoadBackdrop();return;
            }
        }
        if(LevelCompleteWidgetDelay>0 && --LevelCompleteWidgetDelay==0)LevelCompleteWidget=calls.CreateWidget();
        TransitionImageAlpha=Math.Min(TransitionImageAlpha+.02,1.0);
        int delay=WhirlpoolSpinDelay;
        if(delay>0)WhirlpoolSpinDelay=unchecked(delay-1);
        WhirlpoolExpansion+=.001f;
        if(delay<1)WhirlpoolSpeed+=.01f;
        if(WhirlpoolRadiusDelay>0)WhirlpoolRadiusDelay=unchecked(WhirlpoolRadiusDelay-1);
        else
        {
            WhirlpoolCurve.IncInVal(.05);
            WhirlpoolCurveProgress=Math.Min(WhirlpoolCurveProgress+WhirlpoolCurve.GetOutVal()*.01,1.0);
        }
        for(int row=1;row<15;row++)for(int col=1;col<15;col++)
        {
            int at=(row*16+col)*36;
            int edge=Math.Min(Math.Min(row,15-row),Math.Min(col,15-col));
            float angle=WhirlpoolMesh.Float(at+28),radius=WhirlpoolMesh.Float(at+32);
            if(WhirlpoolSpinDelay==0)
            {
                radius-=(float)((edge*.35)*(double)WhirlpoolSpeed);if(radius<0f)radius=0f;
                angle+=(float)((edge*.001)*(double)WhirlpoolSpeed);
                WhirlpoolMesh.Float(at+32,radius);
            }
            if(angle<0f)angle+=6.28318f;
            else if(angle>6.28318f)angle-=6.28318f;
            WhirlpoolMesh.Float(at+28,angle);
            int index=(int)((double)(angle*4096f)/6.28318)%4096;
            float size=WhirlpoolExpansion;
            WhirlpoolMesh.Float(at,(NativeAppWidth/2)+(NativeBoardTrig.Cos(index)*radius)*size);
            WhirlpoolMesh.Float(at+4,(NativeAppHeight/2)+(NativeBoardTrig.Sin(index)*radius)*size);
        }
        if(advance)calls.PrepareNextLevel();
        DirtyRequests=unchecked(DirtyRequests+1);
    }
}
