namespace Sexy;

// Host replacement for the retired Facebook feature/validation service.
// Never constructs credentials, logs in, posts scores or contacts a server.
// PC default prices replace the unavailable downloaded mobile catalog.
// Selection/purchase and three-charge inventory follow the mobile game.
public sealed class OfflineBlitzFeatures
{
    private readonly NativeBlitzAccount account;
    private readonly bool[] renew=new bool[5];
    // PC BoostWidget::Update0x446320, int32 table0x730670. iOS order:
    // Mystery Gem, Detonator, Scrambler, Extra Time, starting Multiplier.
    private static readonly int[] prices=[3000,4000,3000,2000,2000];
    public OfflineBlitzFeatures(NativeBlitzAccount account)
    {
        this.account=account;account.BoostsEnabled=true;account.Loading=false;
        // Authenticated progress is committed locally instead of waiting for
        // a server sync. The old offline transport caps no longer gate play.
        account.Cache.CoinsLocalLimit=account.Cache.XpEarnedLocalLimit=int.MaxValue;
        account.Cache.CoinsLocalLimitException=account.Cache.XpLocalLimitException=false;
        while(account.Cache.Boosts.Count<5)account.Cache.Boosts.Add(new(){Id=account.Cache.Boosts.Count});
        for(int i=0;i<5;i++){var boost=account.Cache.Boosts[i];boost.Price=prices[i];boost.Recharge=3;}
    }
    public int Charges(int id)=>account.BoostCharges(id);
    public bool TakeRenew(int id){bool value=renew[id];renew[id]=false;return value;}
    public int SelectionCost(IEnumerable<int> ids)=>ids.Distinct().Where(id=>Charges(id)<=0).Sum(account.BoostPrice);
    public bool PurchaseSelection(IEnumerable<int> ids)
    {
        var selected=ids.Distinct().ToArray();
        if(selected.Length>3||selected.Any(id=>(uint)id>=5)||SelectionCost(selected)>account.AvailableCoins())return false;
        // Existing inventory is mandatory until exhausted, as in the native
        // selector. Preflight prevents a partial purchase on insufficient funds.
        if(Enumerable.Range(0,5).Any(id=>Charges(id)>0&&!selected.Contains(id)))return false;
        foreach(int id in selected)
        {
            if(Charges(id)<=0&&!account.BuyBoost(id,()=>{},_=>{}))throw new InvalidOperationException("Blitz purchase preflight disagreed with native account.");
            renew[id]=false;
        }
        return true;
    }
    public void PrepareSelection(bool autoRenew)
    {
        // The original selector refresh0xf9e70 repurchases exhausted selected
        // boosts only with Auto-Renew enabled. Its charge count is three.
        for(int id=0;id<5;id++)
        {
            var boost=account.Cache.Boosts[id];
            int owned=unchecked(boost.Charges+boost.ChargesPurchasedLocal),left=unchecked(owned-boost.ChargesUsedLocal);
            if(!autoRenew)renew[id]=false;
            else if(owned>0)renew[id]=left<=0;
            boost.Charges=Math.Max(0,left);boost.ChargesPurchasedLocal=boost.ChargesUsedLocal=0;
        }
    }
    // Offline catalog chosen by the user, not recovered server prices.
    public static int RareGemPrice(BlitzRareGem gem)=>gem switch
    {BlitzRareGem.Moonstone=>15000,BlitzRareGem.Catseye=>25000,BlitzRareGem.PhoenixPrism=>75000,_=>0};
    public bool PurchaseRareGem(BlitzRareGem gem)
    {
        int price=RareGemPrice(gem);if(price<=0||account.AvailableCoins()<price)return false;
        account.Cache.CoinsSpentLocal=unchecked(account.Cache.CoinsSpentLocal+price);return true;
    }
    // Replace server validation with local acceptance. Native Submit still
    // records the round once through RecordGame, retaining its arithmetic.
    public void ResolveBoostedGame(NativeBlitzAccountCalls calls)
    {
        var game=account.Cache.BoostedGame;account.Cache.BoostedGame=null;account.Cache.BoostValidation=0;
        if(game is not null)account.RecordGame(game,calls);
    }
    public void CommitProgress()
    {
        var cache=account.Cache;
        cache.Coins=account.AvailableCoins();cache.CoinsEarnedLocal=cache.CoinsSpentLocal=0;
        if(cache.LocalUser is {} user)
        {
            user.Xp=unchecked(user.Xp+(ulong)cache.XpEarnedLocal);cache.XpEarnedLocal=0;
            user.Score=Math.Max(user.Score,user.LocalScore);
            cache.Level=(int)NativeBlitzProgression.LevelForXp(user.Xp);
        }
    }
}
