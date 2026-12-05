namespace Sexy;

// Objective-C ownership becomes managed references. Defaults are the actual
// BlitzCache::init0xb50c8 / initLocalUser0xb3b58, not a supplied coin inventory.
public sealed class NativeBlitzCache
{
    internal NativeKeyedObject? Archive;
    internal readonly Dictionary<object,NativeKeyedObject> ArchiveObjects=new(ReferenceEqualityComparer.Instance);
    public int Coins,CoinsEarnedLocal,CoinsSpentLocal,CoinsLocalLimit=50000;
    public long XpEarnedLocal;
    public int XpEarnedLocalLimit=5000000,Level,BoostValidation;
    public bool CoinsLocalLimitException,XpLocalLimitException,StatsEnable;
    public NativeBlitzUser? LocalUser;
    public NativeBlitzGameResult? CurrentGame,BoostedGame;
    public NativeBlitzCoinAward? CoinAward;
    public NativeBlitzTournament? CurrentTournament;
    public readonly List<NativeBlitzTournament> Tournaments=[];
    public readonly List<NativeBlitzBoost> Boosts=[];
    public readonly List<NativeBlitzAchievement> Achievements=[];
    public readonly Dictionary<long,NativeBlitzUser> Users=[];

    public static NativeBlitzCache CreateNative()
    {
        var cache=new NativeBlitzCache();
        var user=new NativeBlitzUser{Uid=0,FirstName="Offline",LastName="Player",Name="Offline Player",Gender="neutral"};
        cache.LocalUser=user;cache.Users.Add(user.Uid,user);return cache;
    }
    // BlitzCache::boostAtIndex0xb29ac, unsigned bounds comparison.
    public NativeBlitzBoost? BoostAtIndex(int index)=>unchecked((uint)index)<unchecked((uint)Boosts.Count)?Boosts[index]:null;
    // BlitzCache::getTournamentForTime0xb3340, first matching enumeration entry.
    public NativeBlitzTournament? TournamentForTime(int time)=>Tournaments.FirstOrDefault(t=>time>=t.Start&&time<t.End);
    // BlitzCache::getAchievementIdForScore0xb31c8. Preserve nil NSNumber vs0.
    public long? AchievementIdForScore(int score)=>Achievements.FirstOrDefault(a=>a.ScoreIsValid(score)!=0)?.Id;
}
public sealed class NativeBlitzUser
{
    public long Uid;
    public string? Name,FirstName,LastName,Gender,PicSquare;
    public byte[]? ImageData;
    public object? ImageSource;
    public int Score,LocalScore,LocalScoreTournamentId;
    public ulong Xp;
    public Dictionary<long,NativeBlitzMedal>? ScrapbookMedals;
    // User::getMedalById0xb4254, nil dictionary/message produces nil.
    public NativeBlitzMedal? MedalById(long? id)=>id.HasValue&&ScrapbookMedals is {} medals?medals.GetValueOrDefault(id.Value):null;
}
public sealed class NativeBlitzGameResult
{
    public int TournamentId,LifeCycle,Score,Coins;
    public bool NewHigh,MedalIsFresh;
    public NativeBlitzMedal? Medal;
    public string? StatsLine;
}
public sealed class NativeBlitzBoost
{
    public long? Id;
    public int Price,Recharge,Charges,ChargesPurchasedLocal,ChargesUsedLocal;
}
public sealed class NativeBlitzMedal
{
    public long? Id;
    public int Count,OfflineCount,ModifiedDate;
}
public sealed record NativeBlitzCoinAward(int Coins,string? Message=null);
public sealed record NativeBlitzTournament(int Id,int Start,int End);
public sealed record NativeBlitzAchievement(long? Id,int MinimumScore,int MaximumScore)
{
    // Achievement::scoreIsValid0xb1600. The native zero upper bound is open;
    // negative bounds fail the unsigned>1 check rather than becoming open.
    public byte ScoreIsValid(int score)
    {
        if(score<MinimumScore)return 0;
        if(MaximumScore>=score)return 1;
        uint upper=unchecked((uint)MaximumScore);return upper>1? (byte)0:unchecked((byte)(1-upper));
    }
}
public sealed record NativeBlitzLeaderboardEntry(NativeBlitzUser User)
{
    public readonly long Uid=User.Uid;
    public readonly string Name=User.Name??"";
    public object? Avatar;
    public int Score=User.LocalScore; // FacebookImpl vector+0x5c, entry stride0x14.
}

// Platform/account operations remain explicit. RecordGame and BeginGame below
// own all local score/coin/XP/boost arithmetic and mutation order. Cached
// tournament changes, boost validation and network work have separate bodies.
public sealed record NativeBlitzAccountCalls(Func<int> Time,Func<bool> SessionValid,
    Func<NativeBlitzGameResult,string,string> FormatStatistics,Action<bool,string> PostStats,
    Action<int> NotifyBalance,Action CheckTournament,Action UpdateLeaderboard,
    Func<ulong,float> LevelForXp,Action<int> Sync,Action<int> SetBoostValidation,
    Action ResolveBoostedGame);

public sealed class NativeBlitzAccount
{
    // Original Submit0xc293c format0x2dd5f0. Device/launch strings are the
    // original platform metadata boundaries(+68/+6c), not gameplay data.
    public static string FormatStatistics(int version,ulong uid,string statistics,string device,string launch)
        =>FormattableString.Invariant($"ibb{version},{uid},{statistics},{device},{uid}-{launch}");
    // CheckTournament0xbc45c and cache clearUserScores0xb2610. Identity is
    // the actual cached object, matching the original ObjC pointer comparison.
    public void CheckTournament(int now,Action logout,Action save)
    {
        var tournament=Cache.TournamentForTime(now);if(ReferenceEquals(tournament,Cache.CurrentTournament))return;
        if(tournament is null){Cache.CurrentTournament=null;logout();}
        else
        {
            foreach(var user in Cache.Users.Values){user.Score=0;user.LocalScore=0;user.LocalScoreTournamentId=0;}
            Cache.CurrentTournament=tournament;TournamentChanged=true;
        }
        save();
    }
    public NativeBlitzCache Cache {get;}
    public readonly List<NativeBlitzLeaderboardEntry> Leaderboard=[];
    public int State,BoostNotice,LocalLeaderboardIndex=-1; // +8/+14/+54.
    public bool BoostsEnabled,FreshMedal,TournamentChanged,Loading=true,UpdateRequired; // +c/+3c/+3d/+3e/+3f.
    // Legacy inferred name kept as an alias. c35bc's response3 and notice16
    // identify +3f as required-update status, not offline network state.
    public bool Offline {get=>UpdateRequired;set=>UpdateRequired=value;}
    public string UpdateMessage=""; // Original std::wstring+44; ctor0xc44d0.
    // Coin-award bridge0xba168/0xbc820; NSString->wstring yields empty for nil.
    public string CoinAwardMessage=>Cache.CoinAward?.Message??"";
    public bool HasSession; // Original pointer+0x78 !=0, distinct from session validity.
    public NativeBlitzAccount(NativeBlitzCache cache)=>Cache=cache;

    // Original RebuildLeaderboard0xc2f78's state0 offline branch admits only
    // the actual local-user object. This produces at most one row for the
    // native users dictionary keyed by uid; no friend sorting is introduced.
    public void RebuildOfflineLeaderboard(Action<object> destroyAvatar,Func<byte[],object?> decodeAvatar,Action changed)
    {
        if(State!=0)throw new InvalidOperationException("The logged-in leaderboard uses its separate native path.");
        foreach(var entry in Leaderboard)if(entry.Avatar is {} avatar)destroyAvatar(avatar);
        Leaderboard.Clear();
        foreach(var user in Cache.Users.Values)
        {
            if(!ReferenceEquals(user,Cache.LocalUser))continue;
            var entry=new NativeBlitzLeaderboardEntry(user);
            if(user.ImageData is {} bytes)entry.Avatar=decodeAvatar(bytes);
            Leaderboard.Add(entry);
        }
        UpdateOfflineLeaderboard(changed);
    }
    // State0 branch of sort/local-index/listener callback0xc1b8c. Native
    // leaves the index unchanged when a nonnull local user is not found.
    public void UpdateOfflineLeaderboard(Action changed)
    {
        if(State!=0)throw new InvalidOperationException("The logged-in leaderboard uses its separate native path.");
        if(Cache.LocalUser is null)LocalLeaderboardIndex=0;
        else
        {
            int index=Leaderboard.FindIndex(entry=>entry.Uid==Cache.LocalUser.Uid);
            if(index>=0)LocalLeaderboardIndex=index;
        }
        changed();
    }
    // Name/score/avatar getters0xbb510/0xbb4c8/0xbb47c. Invalid indices
    // produce the original empty literal0x2acbfc, zero and null respectively.
    public string LeaderboardName(int index)=>LeaderboardAt(index)?.Name??"";
    public int LeaderboardScore(int index)=>LeaderboardAt(index)?.Score??0;
    public object? LeaderboardAvatar(int index)=>LeaderboardAt(index)?.Avatar;
    private NativeBlitzLeaderboardEntry? LeaderboardAt(int index)=>index>=0&&index<Leaderboard.Count?Leaderboard[index]:null;

    // FacebookImpl availableCoins0xb9f08, boosts0xb9f64/0xb9fdc.
    public int AvailableCoins()=>unchecked(Cache.Coins+Cache.CoinsEarnedLocal-Cache.CoinsSpentLocal);
    public int BoostCharges(int index)
    {var boost=Cache.BoostAtIndex(index);return boost is null?0:unchecked(boost.Charges+boost.ChargesPurchasedLocal-boost.ChargesUsedLocal);}
    public int BoostRecharge(int index)=>Cache.BoostAtIndex(index)?.Recharge??0;
    public int BoostPrice(int index)=>Cache.BoostAtIndex(index)?.Price??0; // Bridge0xba01c, nil returns0.
    // FacebookImpl::CanBuyBoost0xb9ccc / BuyBoost0xbf2c0. Catalogs are
    // supplied by the host; this is the native local purchase arithmetic.
    public bool CanBuyBoost(int index)
    {
        var boost=Cache.BoostAtIndex(index);
        return boost is not null&&unchecked(boost.Charges+boost.ChargesPurchasedLocal)==0&&
            BoostSlotsAvailable()&&boost.Price<=AvailableCoins();
    }
    public bool BuyBoost(int index,Action boostsChanged,Action<int> balanceChanged)
    {
        var boost=Cache.BoostAtIndex(index);if(boost is null||!CanBuyBoost(index))return false;
        Cache.CoinsSpentLocal=unchecked(Cache.CoinsSpentLocal+boost.Price);
        boost.ChargesPurchasedLocal=boost.Recharge;
        boostsChanged();balanceChanged(AvailableCoins());return true;
    }
    // Bridge0xb9d8c (+10c), used by CoinBank's cost visibility. Counts owned
    // plus locally purchased charges, before subtracting used charges.
    public bool BoostSlotsAvailable()
    {
        int count=0;for(int i=0;i<5;i++){var b=Cache.BoostAtIndex(i);if(unchecked((b?.Charges??0)+(b?.ChargesPurchasedLocal??0))>0)count++;}return count<3;
    }
    public BlitzRoundAccountCalls RoundCalls(NativeBlitzAccountCalls c)=>new(AvailableCoins,()=>BeginGame(c),BoostRecharge,BoostCharges);

    // Complete BeginGame0xc1234, excluding only logging/ObjC ownership. In this
    // target any nonzero original or locally purchased charges qualify; it
    // does not test the remaining-charge subtraction used by BoostCharges.
    public BlitzBoostUse BeginGame(NativeBlitzAccountCalls c)
    {
        var game=new NativeBlitzGameResult();Cache.CurrentGame=game;
        game.TournamentId=0;game.LifeCycle=0;game.Medal=null;game.NewHigh=false;
        uint mask=0;int count=0;
        if(!BoostsEnabled)return new(mask,count);
        for(int i=0;i<5;i++)
        {
            var boost=Cache.BoostAtIndex(i);
            if(boost is null||boost.Charges==0&&boost.ChargesPurchasedLocal==0)continue;
            boost.ChargesUsedLocal=unchecked(boost.ChargesUsedLocal+1);mask|=1u<<i;count++;
        }
        if(mask!=0){Cache.BoostedGame=game;c.SetBoostValidation(1);c.Sync(7);}
        return new(mask,count);
    }

    // Full local mutation/routing of Submit0xc293c; NSNumber identity for
    // tournament IDs becomes value identity, while game/medal identity remains
    // actual managed ownership. Retain the original low-byte completed flag.
    public void Submit(BlitzRoundSubmission submission,NativeBlitzAccountCalls c)
    {
        var tournament=Cache.TournamentForTime(c.Time());var game=Cache.CurrentGame;
        if(game is not null)
        {
            game.TournamentId=tournament?.Id??0;game.Score=submission.Score;game.Coins=submission.Coins;
            if(submission.Statistics is not null)game.StatsLine=c.FormatStatistics(game,submission.Statistics);
            if(unchecked((byte)submission.Flag)==0)game.LifeCycle=2;
            else
            {
                game.LifeCycle=1;
                if(Cache.LocalUser is {} user)
                {
                    long? award=Cache.AchievementIdForScore(submission.Score);
                    game.Medal=user.MedalById(award);game.NewHigh=user.Score<submission.Score;
                    if(game.NewHigh&&game.Medal is not null)
                    {
                        long? previous=Cache.AchievementIdForScore(user.LocalScore);
                        if(award.HasValue&&(!previous.HasValue||award.Value>previous.Value))game.MedalIsFresh=true;
                    }
                }
            }
            if(game.StatsLine is {} statistics)c.PostStats(game.LifeCycle==1,statistics);
        }
        if(ReferenceEquals(game,Cache.BoostedGame)){c.ResolveBoostedGame();return;}
        RecordGame(game,c);
    }

    // Complete RecordGame0xc1eb0 local path and original boundary order. ObjC
    // nil getters return zero and nil setters do nothing. Preserve int32 coin
    // overflow, signed int64 XP sum/cap and the local-score tournament gate.
    public void RecordGame(NativeBlitzGameResult? game,NativeBlitzAccountCalls c)
    {
        int life=game?.LifeCycle??0;
        if(life!=3)
        {
            int added=unchecked(Cache.CoinsEarnedLocal+(game?.Coins??0));
            if(added<Cache.CoinsLocalLimit)Cache.CoinsEarnedLocal=added;
            else
            {
                if(Cache.CoinsEarnedLocal<Cache.CoinsLocalLimit)Cache.CoinsLocalLimitException=true;
                Cache.CoinsEarnedLocal=Cache.CoinsLocalLimit;
            }
            long xp=unchecked(Cache.XpEarnedLocal+(long)(game?.Score??0));
            if(xp<(long)Cache.XpEarnedLocalLimit)Cache.XpEarnedLocal=xp;
            else
            {
                if(Cache.XpEarnedLocal<(long)Cache.XpEarnedLocalLimit)Cache.XpLocalLimitException=true;
                Cache.XpEarnedLocal=Cache.XpEarnedLocalLimit;
            }
            c.NotifyBalance(AvailableCoins());
        }
        life=game?.LifeCycle??0; // Native re-reads after the balance listeners.
        if(life==1&&game?.Medal is {} medal)medal.OfflineCount=unchecked(medal.OfflineCount+1);
        var user=Cache.LocalUser;
        if(life==1&&(user?.LocalScore??0)<(game?.Score??0)&&game?.TournamentId==(Cache.CurrentTournament?.Id??0))
        {
            if(user is not null){user.LocalScore=game.Score;user.LocalScoreTournamentId=game.TournamentId;}
            if(LocalLeaderboardIndex>=0&&unchecked((uint)LocalLeaderboardIndex)<unchecked((uint)Leaderboard.Count)&&
                (user?.Score??0)<game.Score)
            {Leaderboard[LocalLeaderboardIndex].Score=game.Score;c.UpdateLeaderboard();}
            if(game.Medal is {} fresh&&game.MedalIsFresh){FreshMedal=true;fresh.ModifiedDate=c.Time();}
        }
        c.CheckTournament();
        if(c.SessionValid())
        {
            Cache.Level=unchecked((int)c.LevelForXp(Cache.LocalUser?.Xp??0));c.Sync(5);
        }
    }

    // Exact field getters used by native entry0x3710c and completion0x36690.
    // Coin-award query0xba1b4 tests an actual optional object and its coins.
    // Callers must not default unknown slots.
    public int Query(int slot)=>slot switch
    {
        0x44=>HasSession?1:0,0x4c=>TournamentChanged?1:0,0x50=>Loading?1:0,0x54=>UpdateRequired?1:0,
        0x5c=>State,0x74=>Cache.CurrentTournament?.Start??0,0x7c=>LocalLeaderboardIndex,
        0x9c=>Cache.CurrentGame is {LifeCycle:1} game?game.Score:0,
        0xac=>FreshMedal?1:0,0xb4=>BoostNotice,
        0xcc=>Cache.CoinAward is {Coins:not 0}?1:0,0xd0=>Cache.CoinAward?.Coins??0,
        0xf4=>BoostsEnabled?1:0,
        0xe0=>Cache.CoinsLocalLimitException?1:0,0xec=>Cache.XpLocalLimitException?1:0,
        0xdc=>Cache.CoinsLocalLimit,0xe8=>Cache.XpEarnedLocalLimit,
        _=>throw new NotSupportedException($"Original account query+0x{slot:x} requires its translated body.")
    };
    // Acknowledgements0xb8f58/0xba0d0/0xba05c.
    public void Acknowledge(int slot)
    {
        if(slot==0xb0)FreshMedal=false;
        else if(slot==0xd8)Cache.CoinAward=null; //0xba144 -> setCoinAward:nil.
        else if(slot==0xe4)Cache.CoinsLocalLimitException=false;
        else if(slot==0xf0)Cache.XpLocalLimitException=false;
        else throw new NotSupportedException($"Original account command+0x{slot:x} requires its translated body.");
    }
}
