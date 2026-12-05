namespace Sexy;

// Original GameApp defaults assigned by 0x00039ec8 (0x3a0fc–0x3a1b0).
// Values remain separate from mode/board state, as in the target application.
public sealed record BoardTuning
{
    public int ClassicPointsBase {get;init;}=500; // App +0x294
    public double ClassicPointsStep {get;init;}=150; // +0x298
    public double ClassicMultiplierBase {get;init;}=1; // +0x2a0
    public double ClassicMultiplierStep {get;init;}=.5; // +0x2a8
    public int EndlessPointsBase {get;init;}=500; // +0x2b0
    public double EndlessPointsStep {get;init;}=150; // +0x2b4
    public double EndlessMultiplier {get;init;}=10; // +0x2bc
    public int ActionTimeBase {get;init;}=300; // +0x2c4
    public double ActionTimeStep {get;init;}=50; // +0x2c8
    public double ActionTimeAcceleration {get;init;}=10; // +0x2d0
    public double ActionMultiplierBase {get;init;}=20; // +0x2d8
    public double ActionMultiplierStep {get;init;}=10; // +0x2e0
    public double TimedAwardBase {get;init;}=.2; // +0x308
    public double TimedAwardScale {get;init;}=.002; // +0x310
    public double TimedAwardCap {get;init;}=1; // +0x318
    public static BoardTuning Original {get;}=new();
}
