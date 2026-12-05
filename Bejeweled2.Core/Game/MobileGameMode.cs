namespace Sexy;

// iOS GameApp +0x250 mode IDs. PC swaps Original/Twilight's4/8;
// keep mobile save/profile indexes and translate that boundary explicitly.
public enum MobileGameMode
{
    Classic=0,
    Action=1,
    Puzzle=2, // User-requested PC Puzzle addition, separate controller/data.
    Endless=3,
    Original=4,
    Hyper=5,
    Cognito=6,
    Finity=7,
    Twilight=8,
    Blitz=9
}

public static class OriginalSaveNames
{
    // ARMv7 0x00011338, original filename pointer table recovered through
    // literal 0x00011734 + PC base 0x000113f4. Blitz uses its separate codec.
    public static string ForMode(MobileGameMode mode)=>mode switch
    {
        MobileGameMode.Classic=>"normal.sav",
        MobileGameMode.Action=>"timed.sav",
        MobileGameMode.Endless=>"endless.sav",
        MobileGameMode.Original=>"s_normal.sav",
        MobileGameMode.Hyper=>"s_timed.sav",
        MobileGameMode.Cognito=>"s_puzzle.sav",
        MobileGameMode.Finity=>"s_endless.sav",
        MobileGameMode.Twilight=>"twilight.sav",
        MobileGameMode.Blitz=>"blitz.sav",
        _=>throw new ArgumentOutOfRangeException(nameof(mode))
    };
}
