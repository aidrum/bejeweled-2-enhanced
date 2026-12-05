namespace Sexy;

// Native process-wide counters used by Board.Update, shared across board
// replacement. Explicit ownership also allows deterministic fixture playback.
public sealed class BoardUpdateCadence
{
    public int SlowMotionCounter; // 0x0033c4c0, BSS zero initially.
    public byte AlternateFrame;   // 0x002e55a8, initialized zero.
}

public sealed partial class CBoardBej2State
{
    public bool SlowMotion; // +0x34e8
    public bool HalfRate;   // +0x3a5e
    public bool PcSecretSlomo; // PC0x5ad294: halve the regular update count.
    public bool Autoplay;   // +0x3a69, native internal option, not a new mode.
    public int DisplayedScore; // +0x3370
    public int ProgressStart,ProgressTarget; // +0x3400,+0x3404
    public double TimePenalty; // +0x340c

    // ARMv7 0x0006980c. Called by the 100 Hz host; the callback is the native
    // DoUpdate virtual slot +0x18c. That larger routine is translated separately.
    public void Update(BoardUpdateCadence cadence,Action doUpdate)
    {
        if(SlowMotion)
        {
            cadence.SlowMotionCounter=unchecked(cadence.SlowMotionCounter+1);
            if(cadence.SlowMotionCounter<8)return;
            cadence.SlowMotionCounter=0;
        }
        cadence.AlternateFrame^=1;
        int count=DoubleUpdateMode?2:1;
        if(HalfRate||PcSecretSlomo)count=(count+cadence.AlternateFrame)>>1;
        if(EndlessMode && GameState==1 && unchecked(DisplayedScore-ProgressStart-(int)TimePenalty)<unchecked(ProgressTarget-ProgressStart) && Autoplay)
            UpdateAutoplay();
        for(int i=0;i<count;i++)doUpdate();
    }

    // The original internal autoplay branch scans in row/column/direction order,
    // probes the neighbor moved into the current slot and swaps that neighbor.
    // It uses the same native direction table as the legal-move scan, but the
    // source passed to BeginSwap is deliberately the opposite end of the probe.
    private void UpdateAutoplay()
    {
        for(int row=0;row<8;row++)
        {
            for(int col=0;col<8;col++)
            {
                int index=row*8+col;CPieceBej2? source=Grid[index];
                foreach(NativePoint direction in NeighborDirections)
                {
                    int nx=col+direction.X,ny=row+direction.Y;
                    if(nx<0 || nx>7 || ny<0 || ny>7)continue;
                    int otherIndex=ny*8+nx;CPieceBej2? other=Grid[otherIndex];
                    if(other is null)continue;
                    bool legal=source?.Color==10;
                    if(other.Color<7)
                    {
                        Grid[index]=other;Grid[otherIndex]=source;
                        int left=col,right=col,top=row,bottom=row;
                        while(left>0 && Grid[row*8+left-1] is {} a && a.Color==other.Color)left--;
                        while(right<7 && Grid[row*8+right+1] is {} b && b.Color==other.Color)right++;
                        while(top>0 && Grid[(top-1)*8+col] is {} c && c.Color==other.Color)top--;
                        while(bottom<7 && Grid[(bottom+1)*8+col] is {} d && d.Color==other.Color)bottom++;
                        Grid[index]=source;Grid[otherIndex]=other;
                        legal|=right-left>=2 || bottom-top>=2;
                    }
                    if(!legal)continue;
                    BeginSwap(other,-direction.X,-direction.Y);return;
                }
            }
        }
    }
}
