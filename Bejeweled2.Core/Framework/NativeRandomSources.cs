namespace Sexy;

// The static initializer0xbfa8 ->0xbe9c constructs one process-wide MT at
// 0x2f644c via0xc58c (seed4357). Global Rand0x10cbc8 advances that same state.
// Explicit instances model a fresh native process for independent captures.
// Libc is an independent platform stream, seeded by app Init0x15c4b0;
// ordinary board construction must retain it across mode changes and Continue.
public sealed class NativeRandomSources
{
    public static NativeRandomSources Process {get;}=new();
    public MTRand Global {get;}=new();
    public NativeDarwinRandom Libc {get;}=new();
}
