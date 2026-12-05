namespace Sexy;

public sealed partial class CBoardBej2State
{
    public bool EndlessMode;           // +0xcbf
    public bool TimedMode;             // +0xe8
    public int LevelNumber;            // +0xb94
    public int SpawnOffset100;         // +0x100
    public int SpawnOffset104;         // +0x104
    public int DirtyRequests;          // Managed presentation notification.

    // Original neighbor table at 0x002ac284, consumed by 0x00065de8.
    private static readonly NativePoint[] NeighborDirections = [new(1,0),new(-1,0),new(0,1),new(0,-1)];

    // ARMv7 0x00065de8. The native implementation unrolls the seven upward
    // source slots; this preserves the column/pass order and shared last speed.
    public void ApplyGravityAndRefill()
    {
        for (int row=7;row>=0;row--)
            for(int col=0;col<8;col++)
                if(Grid[row*8+col] is { } p && p.Int(0x78)>0) return;

        var created = new List<CPieceBej2>();
        bool moved;
        do
        {
            moved=false;
            for(int col=0;col<8;col++)
            {
                CPieceBej2? bottom=Grid[56+col];
                bool hole=bottom is null;
                int edgeY=PcSecretRules?PieceTargetY(0):0;
                if(bottom is not null && (GravityInverted?bottom.Y>0:bottom.Y<0)) edgeY=(int)bottom.Y;
                double lastSpeed=0;
                for(int row=6;row>=0;row--)
                {
                    CPieceBej2? piece=Grid[row*8+col];
                    if(piece is null)
                    {
                        if(hole) Grid[(row+1)*8+col]=null;
                        hole=true;
                        continue;
                    }
                    if(GravityInverted?piece.Y>edgeY:piece.Y<edgeY) edgeY=(int)piece.Y;
                    if(!hole) continue;
                    float speed=piece.Float(0x1c);
                    if(speed==0f)
                    {
                        speed=GravityInverted?speed-1f:speed+1f;
                        piece.Float(0x1c,speed);
                        piece.Int(0x5c,Tick);
                    }
                    lastSpeed=speed;
                    piece.Row=unchecked(piece.Row+1);
                    Grid[(row+1)*8+col]=piece;
                    moved=true;
                }
                if(!hole) continue;
                if(PuzzleMode) { Grid[col]=null; continue; }
                var newborn=new CPieceBej2 { Col=col,Row=0,X=col*40f };
                newborn.Float(0x1c,(float)(GravityInverted?lastSpeed+0.35:lastSpeed-0.55));
                newborn.Int(0x5c,Tick);
                if(GravityInverted)
                {
                    newborn.Y=edgeY+58-SpawnOffset104;
                    float outside=PcSecretRules?360:768-SpawnOffset100;
                    if(newborn.Y<outside) newborn.Y=outside;
                }
                else
                {
                    newborn.Y=edgeY-58-SpawnOffset104;
                    if(newborn.Y>-40f) newborn.Y=-40-SpawnOffset100;
                }
                Grid[col]=newborn;
                created.Add(newborn);
                moved=true;
            }
        }while(moved);

        if(created.Count>0)
        {
            bool allowNoMove=!EndlessMode && !TimedMode && (LevelNumber!=0 || SecretMode);
            int assignments=0;
            while(true)
            {
                int previousColor=0;
                bool sameColor=true;
                for(int i=0;i<created.Count;i++)
                {
                    CPieceBej2 piece=created[i];
                    piece.Color=(int)(Random.Next()%7);
                    piece.Byte(0x70,0);piece.Int(0x58,0);
                    if(LegacyScoreVariant)
                    {
                        if((Random.Next()%1000)/1000.0<0.02) { piece.Color=9;piece.Int(0x58,5); }
                        else if((Random.Next()%1000)/1000.0<0.01) piece.Color=8;
                        else if((Random.Next()%1000)/1000.0<0.05) piece.Byte(0x70,1);
                    }
                    assignments++;
                    if(assignments>499 && i==0)
                    {
                        if(EndlessMode||PcSecretRules) piece.Color=10;
                        allowNoMove=true;
                    }
                    if(i==0) previousColor=piece.Color;
                    else if(piece.Color!=previousColor) sameColor=false;
                }
                if(HasLegalMove() || allowNoMove)
                {
                    if(created.Count>1 && LegacyScoreVariant && sameColor && assignments>1) created[1].Byte(0x70,1);
                    break;
                }
                allowNoMove=false;
            }
        }
        DirtyRequests=unchecked(DirtyRequests+1);
        GameState=0;
        ComboSoundIndex=unchecked(ComboSoundIndex+1);
    }

    // The legal-move probe embedded in 0x00065de8. Only the temporary grid
    // pointer swap occurs; piece coordinates and every pointer are restored.
    public bool HasLegalMove()
    {
        for(int row=0;row<8;row++)
        {
            for(int col=0;col<8;col++)
            {
                int index=row*8+col;
                CPieceBej2? source=Grid[index];
                foreach(NativePoint direction in NeighborDirections)
                {
                    int nx=col+direction.X,ny=row+direction.Y;
                    if(nx<0 || nx>=8 || ny<0 || ny>=8) continue;
                    int neighbor=ny*8+nx;
                    CPieceBej2? target=Grid[neighbor];
                    if(target is null) continue;
                    bool hyper=source?.Color==10;
                    if(target.Color>=7) { if(hyper) return true; continue; }
                    Grid[index]=target;Grid[neighbor]=source;
                    int left=col,right=col,top=row,bottom=row;
                    while(left>0 && Grid[row*8+left-1] is { } l && l.Color==target.Color)left--;
                    while(right<7 && Grid[row*8+right+1] is { } r && r.Color==target.Color)right++;
                    while(top>0 && Grid[(top-1)*8+col] is { } t && t.Color==target.Color)top--;
                    while(bottom<7 && Grid[(bottom+1)*8+col] is { } b && b.Color==target.Color)bottom++;
                    Grid[index]=source;Grid[neighbor]=target;
                    if(right-left>=2 || bottom-top>=2 || hyper)return true;
                }
            }
        }
        return false;
    }
}
