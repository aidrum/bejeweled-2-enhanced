namespace Sexy;

// Renderer-independent portions of the original CBoardBej2. The UI host will
// own this state; no replacement match/scoring rules are introduced here.
public sealed partial class CBoardBej2State
{
    public CPieceBej2?[] Grid { get; } = new CPieceBej2?[64]; // Native +0xb9c, row-major.
    public MTRand Random { get; }
    public MTRand GlobalRandom { get; }
    public bool GravityInverted; // Native +0xcc3; legacy mode flag.
    public int GameState;         // Native +0xc0.
    public int FieldEC;           // Native +0xec, role still under analysis.
    public float Field3494;       // Native +0x3494.

    public CBoardBej2State(MTRand random, MTRand globalRandom)
    {
        Random = random;
        GlobalRandom = globalRandom;
    }

    // ARMv7 0x00064138, including its original row/column rejection order.
    // Native std allocator/deallocator becomes CLR object lifetime. Color draws
    // use the board's generator; birth-position jitter uses the global generator.
    public void InitializePieces()
    {
        Field3494 = 1f;
        GameState = 0;
        FieldEC = 0;
        for (int row = 7; row >= 0; row--)
            for (int col = 0; col < 8; col++)
                Grid[row * 8 + col] = null;

        for (int row = 7; row >= 0; row--)
        {
            for (int col = 0; col < 8; col++)
            {
                var piece = new CPieceBej2 { Col = col, Row = row, X = col * 40f };
                int previousY = GravityInverted ? 840 : -40;
                if (row != 7) previousY = (int)Grid[(row + 1) * 8 + col]!.Y;
                int jitter = (int)(GlobalRandom.Next() % 240);
                if(PcSecretRules&&AlternatingGravity)
                {
                    // PC0x597efd uses800/up,0/down and100+rand%240.
                    // Adapt its absolute84px coordinates to mobile-local40px.
                    float previous=row==7?(GravityInverted?800-32:-32)*40f/84f:Grid[(row+1)*8+col]!.Y;
                    piece.Y=previous+(GravityInverted?1:-1)*(100+jitter)*40f/84f;
                }
                else piece.Y = GravityInverted ? previousY + 56 + jitter : previousY - 56 - jitter;
                Grid[row * 8 + col] = piece;
                do { piece.Color = (int)(Random.Next() % 7); }
                while (HasInitialMatch());
            }
        }
    }

    // The original function unrolls each eight-element line. Keep its treatment
    // of nulls, special colors and run length while expressing repeated steps as
    // a loop. This routine is only the rejection scan used by InitializePieces.
    private bool HasInitialMatch()
    {
        for (int row = 0; row < 8; row++)
            if (LineHasMatch(row * 8, 1)) return true;
        for (int col = 0; col < 8; col++)
            if (LineHasMatch(col, 8)) return true;
        return false;
    }

    private bool LineHasMatch(int start, int stride)
    {
        CPieceBej2? first = Grid[start];
        int previous = first?.Color ?? -1;
        int count = first is null ? 0 : 1;
        for (int i = 1; i < 8; i++)
        {
            CPieceBej2? piece = Grid[start + i * stride];
            if (piece is null) { previous = -1; continue; }
            int color = piece.Color;
            count = color < 7 && color == previous ? count + 1 : 1;
            if (count == 3) return true;
            previous = color;
        }
        return false;
    }
}
