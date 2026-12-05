namespace Sexy;

public readonly record struct NativePoint(int X, int Y);
public readonly record struct NativeColor(int R, int G, int B, int A = 255);
public sealed record ScoreEffect(int Points, int X, int Y, NativeColor Color, int Duration,
    float FieldA0, float FieldA8, float FieldAC);
public readonly record struct SoundEvent(string Resource, int Pan);

public sealed partial class CBoardBej2State
{
    public int Tick;                         // +0x20
    public int Score;                        // +0xdc
    public bool ClassicMode = true;          // +0xcbd
    public bool PuzzleMode;                  // +0xcbe (legacy, not exposed as a mode)
    public bool SecretMode;                  // +0xcc0
    public bool LegacyScoreVariant;          // +0xcc2
    public bool DisableMatches;              // +0xcc4
    public int HintUseCount;                 // +0xe3c
    public bool FieldE69;
    public double ScoreMultiplier = 1.0;     // +0x3358
    public int CascadeLines;                 // +0x3374
    public int ComboSoundIndex;              // +0x3378
    public int Field3394;
    public int PowerCreatedCount;            // +0x339c
    public int HyperCreatedCount;            // +0x33a0
    public int Field33B8;
    public int CascadeScore;                 // +0x33bc
    public int RefillTime = -1;              // +0x33c0
    public int MatchVoiceTier;               // +0x34f0
    public List<ScoreEffect> ScoreEffects { get; } = [];
    public List<SoundEvent> SoundEvents { get; } = [];

    // Palette at native 0x0033c380, initialized by 0x00008b3c through 0x0000be1c.
    private static readonly NativeColor[] MatchColors =
    [new(255,255,64),new(255,255,255),new(64,128,255),new(255,153,153),
     new(255,64,255),new(255,181,145),new(64,255,64),new(64,64,64),new(64,64,64),new(255,255,255),
     new(255,255,64)]; // Color 10 reads the next initialized palette at 0x0033c420.

    // ARMv7 0x00010750: original pan units, intentionally not normalized here.
    public static int SoundPan(int x)
    {
        double displacement = unchecked(x - 160) / 320.0;
        return (int)((displacement + displacement) * 800.0);
    }

    // ARMv7 0x0006cb5c. Native allocation/font/wstring ownership becomes a
    // presentation event; score mutation and every effect parameter are retained.
    public void AddPoints(int points, int x, int y, NativeColor color)
    {
        if (PuzzleMode && (!SecretMode || HintUseCount >= 1)) return;
        int units = (int)Math.Min(points / ScoreMultiplier, 80.0);
        int duration = Math.Min(unchecked(units * 2 + 70), 180);
        float scale = units * BitConverter.Int32BitsToSingle(0x3bc49ba6) + 0.5f;
        float velocity = (float)(0.86 + units * 0.0015);
        velocity = Math.Min(velocity, BitConverter.Int32BitsToSingle(0x3f7645a2));
        var effect=new ScoreEffect(points, x, y, color, duration, scale,
            velocity, BitConverter.Int32BitsToSingle(0x3c9374bc));
        ScoreEffects.Add(effect);
        if(MeasureScoreText is {} measure)
        {
            string text=points.ToString(System.Globalization.CultureInfo.InvariantCulture);
            ScoreTexts.Add(new NativeScoreText(text,x,y,duration,0,color,ScoreTextAppWidth,measure(text))
            {DestScale=effect.FieldA0,ScaleDampening=effect.FieldA8,ScaleDifferenceMult=effect.FieldAC});
        }
        Score = unchecked(Score + points);
    }

    // ARMv7 0x0006f19c. The original invokes its power-explosion routine after
    // both directional passes. The caller supplies that ported routine through
    // detonate so event order and score side effects remain inside this call.
    public bool ResolveMatches(Action<int,int> detonate)
    {
        if (CascadeLines == 0) { CascadeScore = 0; Field33B8 = 0; }
        if (DisableMatches) return false;
        int oldScore = Score, groups = 0, sumGroupX = 0;
        bool madePower = false, madeHyper = false;
        var powerExplosions = new List<NativePoint>();
        for (int direction = 0; direction < 2; direction++)
        {
            for (int line = 0; line < 8; line++)
            {
                int length = 0, previousColor = -1, startCol = 0, startRow = 0;
                for (int position = 0; position < 8; position++)
                {
                    int col = direction == 0 ? line : position;
                    int row = direction == 0 ? position : line;
                    CPieceBej2? current = Grid[row * 8 + col];
                    int color = current is null ? -1 : current.Int(0x60) == Tick ? current.Int(0x64) : current.Color;
                    if (current is not null && color < 7 && color == previousColor)
                    {
                        length++;
                        if (position != 7) continue;
                    }
                    if (length > 2)
                    {
                        groups++;
                        int recentTick = 0, recentCount = 0, recentColSum = 0, recentRowSum = 0;
                        int powerCount = 0, xSum = 0, ySum = 0;
                        for (int y = startRow; y <= row; y++)
                        {
                            for (int x = startCol; x <= col; x++)
                            {
                                CPieceBej2? piece = Grid[y * 8 + x];
                                if (piece is null || piece.Color != previousColor) continue;
                                if (piece.Byte(0x70) != 0 && piece.Int(0x74) != Tick)
                                {
                                    powerCount++;
                                    piece.Byte(0x70, 0);
                                    powerExplosions.Add(new NativePoint(piece.Col,piece.Row));
                                }
                                int fallTick = piece.Int(0x5c);
                                if (fallTick > recentTick)
                                {
                                    recentColSum = 0; recentRowSum = 0; recentCount = 1; recentTick = fallTick;
                                    recentColSum += piece.Col; recentRowSum += piece.Row;
                                }
                                else if (fallTick == recentTick)
                                {
                                    recentCount++; recentColSum += piece.Col; recentRowSum += piece.Row;
                                }
                                xSum = unchecked(xSum + (int)piece.X);
                                ySum = unchecked(ySum + (int)piece.Y);
                                if (piece.Byte(0x9c) == 0 || (ClassicMode && SecretMode))
                                {
                                    if (piece.Int(0x74) != Tick)
                                    {
                                        piece.Byte(0x9c,1);
                                        piece.Int(0xa0,0);
                                    }
                                }
                                else
                                {
                                    piece.Byte(0x70,1); piece.Byte(0x9c,0); piece.Int(0x74,Tick);
                                    FieldE69 = true; madePower = true;
                                }
                            }
                        }
                        // PC0x5a7ec1 rounds toward the mirrored side so a
                        // mirrored Cognito four/five-match keeps its solution.
                        int centerCol = (recentColSum+(PcSecretRules&&MirroredInput?recentCount-1:0)) / recentCount, centerRow = recentRowSum / recentCount;
                        CPieceBej2 center = Grid[centerRow * 8 + centerCol]!;
                        if (!ClassicMode || !SecretMode)
                        {
                            if (length == 4)
                            {
                                center.Byte(0x9c,0); center.Byte(0x70,1); center.Int(0x74,Tick);
                                FieldE69 = false;
                                PowerCreatedCount = unchecked(PowerCreatedCount + 1);
                                madePower = true;
                            }
                            else if (length >= 5)
                            {
                                bool adjacentExplosion = powerExplosions.Any(p => Math.Abs(p.X-center.Col) <= 1 && Math.Abs(p.Y-center.Row) <= 1);
                                if (!adjacentExplosion)
                                {
                                    center.Byte(0x9c,0); center.Int(0x64,center.Color); center.Color=10; center.Int(0x60,Tick);
                                    HyperCreatedCount = unchecked(HyperCreatedCount + 1);
                                    madeHyper = true;
                                }
                            }
                        }
                        int averageX = xSum / length;
                        sumGroupX = unchecked(sumGroupX + averageX);
                        if (!PuzzleMode || (SecretMode && HintUseCount == 0))
                        {
                            int previousLines = CascadeLines;
                            CascadeLines = unchecked(CascadeLines + 1);
                            // PC0x5a7ec1 / config PowerBonus25. Native mobile
                            // default20 stays unchanged outside the requested PC modes.
                            int basePoints = unchecked(powerCount * (PcSecretRules?25:20));
                            if (!LegacyScoreVariant)
                            {
                                basePoints = unchecked(basePoints + (previousLines switch
                                {0=>10,1=>20,2=>30,3=>40,4=>60,5=>80,6=>110,7=>160,_=>210}));
                                if (length != 3)
                                {
                                    basePoints = unchecked(basePoints + length * 10 - 30);
                                    if (length > 5) basePoints = unchecked(basePoints + length * 10 - 50);
                                }
                            }
                            int points = (int)(basePoints * ScoreMultiplier);
                            if (points > 0) AddPoints(points,averageX+20,ySum/length+12,MatchColors[previousColor]);
                            if (RefillTime != -1) RefillTime = (int)Math.Min(Math.Max(CascadeScore / ScoreMultiplier * 3.0,300.0),1200.0);
                        }
                    }
                    previousColor = color; startCol = col; startRow = row; length = 1;
                }
            }
        }
        Field3394 = 0;
        for (int i = 0; i < powerExplosions.Count; i++)
        {
            if (i > 0) Field3394 = unchecked(Field3394 + 1);
            detonate(powerExplosions[i].X,powerExplosions[i].Y);
        }
        if (groups > 0)
        {
            int pan = SoundPan(sumGroupX/groups+20);
            FieldEC = 0;
            SoundEvents.Add(new SoundEvent(madePower ? "SOUND_MULTISHOT" : groups==1 ? "SOUND_TRANSFER" : "SOUND_TRANSFER_BIG",pan));
            if (madeHyper) SoundEvents.Add(new SoundEvent("SOUND_HYPERGEM_CREATE",pan));
            SoundEvents.Add(new SoundEvent("SOUND_COMBO_"+(Math.Min(ComboSoundIndex,5)+1),pan));
        }
        CascadeScore = unchecked(Score + CascadeScore - oldScore);
        if ((int)(ScoreMultiplier * 60.0) <= CascadeScore && MatchVoiceTier < 1) MatchVoiceTier = 1;
        if ((int)(ScoreMultiplier * 125.0) <= CascadeScore && MatchVoiceTier < 2) MatchVoiceTier = 2;
        if ((int)(ScoreMultiplier * 275.0) <= CascadeScore && MatchVoiceTier < 3) MatchVoiceTier = 3;
        return groups > 0;
    }
}
