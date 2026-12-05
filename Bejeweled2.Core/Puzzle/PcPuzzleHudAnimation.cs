namespace Sexy;

// PC PuzzleStateOverlay Update0x5d1c27, Setup0x5d2cd6 and Draw0x5d2004.
// Presentation only: no board state or gameplay random source is touched.
public sealed class PcPuzzleWarpAnimation
{
    public int Tick;
    public int SolvedCount;
    public float Open,Pulse;
    public int OpenDelay,FlashDelay;
    public float Flash;
    public void Reset(int solved){SolvedCount=solved;Open=Math.Min(solved*.25f,1f);Pulse=Flash=0;OpenDelay=FlashDelay=0;}
    // PC completion0x5d19b5 waits250 ticks for its orbit animation.
    // The adapted HUD has no orbit: user-requested opening starts immediately.
    public void SetSolvedCount(int solved)
    {if(solved>SolvedCount){OpenDelay=0;FlashDelay=180;Flash=0;}SolvedCount=solved;}
    public void Update(bool hover)
    {
        Tick=unchecked(Tick+1);
        if(FlashDelay>0){if(--FlashDelay==0)Flash=.0001f;}
        else if(Flash>0){Flash+=.003f;if(Flash>1f)Flash=0;}
        float target=Math.Min(SolvedCount*.25f,1f);
        if(OpenDelay>0)OpenDelay--;
        else if(target!=Open){Open=(target-Open)/200f+.0008f+Open;if(target<Open)Open=target;}
        if(Open<.95f)return;
        if(hover){if(Pulse>.5f)Pulse=1f-Pulse;Pulse=Math.Min(Pulse+.01f,.5f);}
        else{Pulse+=.0055f;if(Pulse>1f)Pulse-=1f;}
    }
    public float ReadyAlpha=>Math.Max(0,(float)(1.0-(1.0-Open)*9.0));
    public float GlowAlpha=>(1f-Math.Abs((Pulse+Pulse)-1f))*ReadyAlpha;
    public NativeColor VaporColor1=>new((int)(Math.Sin(Tick*.02)*50+50),(int)(Math.Sin(Tick*.03279)*55+170),20);
    public int FlashBrightness=>Flash>0?(int)(Math.Abs((float)Math.Sin(((Flash*3.14159f)*2f)*2f))*160.0):0;
    public NativeColor VaporColor2=>new(Math.Min(255,(int)(Math.Sin(Tick*.05)*35+100)+FlashBrightness),Math.Min(255,(int)(Math.Sin(Tick*.05)*35+100)+FlashBrightness),Math.Min(255,20+FlashBrightness));
}

public sealed class PcPuzzlePodAnimation
{
    public bool Solved,Selected;
    public float Lit,Highlight;
    public int RevealDelay,FlashBrightness;
    public void Reset(bool solved){Solved=solved;Lit=solved?1f:0f;Highlight=0;RevealDelay=0;}
    public void SetSolved(bool solved){if(solved&&!Solved)RevealDelay=200;Solved=solved;}
    public void Update()
    {
        if(Solved&&Lit<1f){if(RevealDelay>0)RevealDelay--;else Lit=Math.Min(Lit+.004f,1f);}
        if(Selected)Highlight=Math.Min(Highlight+.06f,1f);
        else Highlight=Math.Max(Highlight-.02f,0f);
    }
    // PC0x5d2718 uses192 and x87 ST1,ST0 multiplication (DC C9),
    // not the misleading destination omitted by the assembly formatter.
    public NativeColor HighlightColor=>new(Math.Min(255,(int)((192.0*Lit)*Highlight)+FlashBrightness),Math.Min(255,(int)(192.0*Highlight)+FlashBrightness),Math.Min(255,(int)((192.0*(1.0-Lit))*Highlight)+FlashBrightness));
    public NativeColor ThumbnailTint
    {
        get
        {
            if(!Solved)return new(255,255,255);
            float inverse=1f-Lit;int rb=48-(int)(inverse*-207.0);
            return new(rb,92-(int)(inverse*-163.0),rb,192-(int)(inverse*-63.0));
        }
    }
}
