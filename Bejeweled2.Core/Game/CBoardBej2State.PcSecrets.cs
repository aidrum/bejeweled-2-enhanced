namespace Sexy;

public sealed partial class CBoardBej2State
{
    // Explicit PC extension. Flags come from PC ctor0x5ad581 compared with
    // ARM0x85cf4; the mobile4/8 names are reversed relative to PC.
    public bool PcSecretRules;
    public bool CognitoMode=>PcSecretRules&&PuzzleMode&&SecretMode;
    public int CognitoSolvedThisLevel;
    // PC GetPieceY0x594bd5 maps logical rows through gravity. Keep drawing
    // coordinates in the mobile40px cell space, independently of grid order.
    public int PieceTargetY(int row)=>(PcSecretRules&&GravityInverted?7-row:row)*40;
}
