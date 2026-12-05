namespace Sexy;

// Exact game coder keys/types from BlitzCache0xb365c/0xb4a4c, User0xb4280/
//0xb62cc, BlitzGameResult0xb3d7c/0xb547c, Boost0xb463c, Achievement0xb3f78,
// ScrapbookMedal0xb40bc and Tournament0xb4960. Foundation's binary container
// is a platform adapter. Unknown archived objects/fields are retained.
public static class NativeBlitzCacheArchive
{
    public static byte[] Write(NativeBlitzCache cache)
    {
        bool loaded=cache.Archive is not null;
        var root=cache.Archive??=new("BlitzCache");
        foreach(string key in new[]{"syncTime","currentTournament","currentGame","boostedGame"})
            if(!root.Fields.ContainsKey(key))root.Object(key,null);
        foreach(string key in new[]{"feedGroups","statsURL"})
            if(!root.Fields.ContainsKey(key))root.Object(key,new Dictionary<object,object?>());
        foreach(string key in new[]{"news","transactions"})
            if(!root.Fields.ContainsKey(key))root.Object(key,new List<object?>());
        // clearProcessedTransaction0xb1e80 runs before encoding the cache.
        if(root.Get("transactions") is List<object?> transactions)
            for(int i=0;i<transactions.Count;)
            {if(transactions[i] is NativeKeyedObject transaction&&transaction.Int("processState")==1)transactions.RemoveAt(i);else i++;}
        root.Object("tournaments",NilCollection("tournaments",cache.Tournaments.Count)?null:cache.Tournaments.Select(t=>(object?)Tournament(t)).ToList());
        root.Object("currentTournament",cache.CurrentTournament is {} tournament?Tournament(tournament):null);
        var achievements=new Dictionary<object,object?>();
        foreach(var achievement in cache.Achievements)if(achievement.Id is {} id)achievements.Add(id,Achievement(achievement));
        root.Object("achievements",NilCollection("achievements",achievements.Count)?null:achievements);
        var users=new Dictionary<object,object?>();foreach(var user in cache.Users)users.Add(user.Key,User(user.Value));
        root.Object("users",NilCollection("users",users.Count)?null:users);root.Object("localUser",cache.LocalUser is {} local?User(local):null);
        root.Object("currentGame",cache.CurrentGame is {} current?Game(current):null);
        root.Object("boostedGame",cache.BoostedGame is {} boosted?Game(boosted):null);
        root.Object("boosts",NilCollection("boosts",cache.Boosts.Count)?null:cache.Boosts.Select(b=>(object?)Boost(b)).ToList());
        root.Primitive("boostValidation",cache.BoostValidation);root.Primitive("statsEnable",cache.StatsEnable);
        root.Primitive("coins",cache.Coins);root.Primitive("coinsEarnedLocal",cache.CoinsEarnedLocal);
        root.Primitive("coinsSpentLocal",cache.CoinsSpentLocal);root.Primitive("coinsLocalLimit",cache.CoinsLocalLimit);
        root.Primitive("coinsLocalLimitException",cache.CoinsLocalLimitException);
        // Native encodeInteger takes the low32 bits although the live field
        // is int64. Decode sign-extends that32-bit integer back into int64.
        root.Primitive("xpEarnedLocal",unchecked((int)cache.XpEarnedLocal));
        root.Primitive("xpEarnedLocalLimit",cache.XpEarnedLocalLimit);
        root.Primitive("xpLocalLimitException",cache.XpLocalLimitException);root.Primitive("level",cache.Level);
        return NativeKeyedArchive.Write(root);

        bool NilCollection(string key,int count)=>loaded&&count==0&&root.Get(key) is null;

        NativeKeyedObject Object(object model,string type)
        {
            if(cache.ArchiveObjects.TryGetValue(model,out var old))return old;
            var result=new NativeKeyedObject(type);cache.ArchiveObjects.Add(model,result);return result;
        }
        NativeKeyedObject User(NativeBlitzUser user)
        {
            var value=Object(user,"User");value.Object("uid",user.Uid);value.Object("name",user.Name);
            value.Object("firstName",user.FirstName);value.Object("lastName",user.LastName);value.Object("gender",user.Gender);
            value.Object("picSquare",user.PicSquare);value.Object("imageData",user.ImageData);value.Object("imageSource",user.ImageSource);
            value.Primitive("score",user.Score);value.Primitive("localScore",user.LocalScore);value.Primitive("localScoreTournamentId",user.LocalScoreTournamentId);
            value.Primitive("xp",unchecked((long)user.Xp));
            Dictionary<object,object?>? medals=null;
            if(user.ScrapbookMedals is {} source){medals=[];foreach(var m in source)medals.Add(m.Key,Medal(m.Value));}
            value.Object("scrapbookMedals",medals);if(!value.Fields.ContainsKey("scrapbookScores"))value.Object("scrapbookScores",null);
            return value;
        }
        NativeKeyedObject Game(NativeBlitzGameResult game)
        {
            var value=Object(game,"BlitzGameResult");value.Primitive("tournamentId",game.TournamentId);
            value.Primitive("lifeCycle",game.LifeCycle);value.Primitive("score",game.Score);value.Primitive("newHigh",game.NewHigh);
            value.Primitive("coins",game.Coins);value.Object("medal",game.Medal is {} medal?Medal(medal):null);
            value.Primitive("medalIsFresh",game.MedalIsFresh);value.Object("statsLine",game.StatsLine);return value;
        }
        NativeKeyedObject Medal(NativeBlitzMedal medal)
        {
            var value=Object(medal,"ScrapbookMedal");value.Object("id",medal.Id);value.Primitive("count",medal.Count);
            value.Primitive("offlineCount",medal.OfflineCount);value.Primitive("modifiedDate",medal.ModifiedDate);return value;
        }
        NativeKeyedObject Boost(NativeBlitzBoost boost)
        {
            var value=Object(boost,"Boost");value.Object("id",boost.Id);value.Primitive("price",boost.Price);
            value.Primitive("recharge",boost.Recharge);value.Primitive("charges",boost.Charges);
            value.Primitive("chargesPurchasedLocal",boost.ChargesPurchasedLocal);value.Primitive("chargesUsedLocal",boost.ChargesUsedLocal);return value;
        }
        NativeKeyedObject Achievement(NativeBlitzAchievement achievement)
        {
            var value=Object(achievement,"Achievement");value.Object("id",achievement.Id);
            if(!value.Fields.ContainsKey("name"))value.Object("name",null);
            value.Primitive("scoreMin",achievement.MinimumScore);value.Primitive("scoreMax",achievement.MaximumScore);return value;
        }
        NativeKeyedObject Tournament(NativeBlitzTournament tournament)
        {
            var value=Object(tournament,"Tournament");value.Primitive("id",tournament.Id);
            value.Primitive("start",tournament.Start);value.Primitive("end",tournament.End);return value;
        }
    }

    public static NativeBlitzCache Read(byte[] bytes)
    {
        var root=NativeKeyedArchive.Read(bytes) as NativeKeyedObject;
        if(root?.ClassName!="BlitzCache")throw new InvalidDataException("Expected the original BlitzCache root.");
        var cache=new NativeBlitzCache{Archive=root};var models=new Dictionary<NativeKeyedObject,object>(ReferenceEqualityComparer.Instance);
        // Original initWithCoder creates an empty savedTransactions array if
        // the decoded value is nil; other decoded collection nils survive.
        if(root.Get("transactions") is null)root.Object("transactions",new List<object?>());
        cache.Coins=root.Int("coins");cache.CoinsEarnedLocal=root.Int("coinsEarnedLocal");cache.CoinsSpentLocal=root.Int("coinsSpentLocal");
        cache.CoinsLocalLimit=root.Int("coinsLocalLimit",50000);cache.XpEarnedLocal=root.Int("xpEarnedLocal");
        cache.XpEarnedLocalLimit=root.Int("xpEarnedLocalLimit",5000000);cache.Level=root.Int("level");
        cache.CoinsLocalLimitException=root.Bool("coinsLocalLimitException");cache.XpLocalLimitException=root.Bool("xpLocalLimitException");
        foreach(var item in Map(root.Get("users")))cache.Users.Add(Convert.ToInt64(item.Key),User(item.Value)!);
        cache.LocalUser=User(root.Get("localUser"));cache.CurrentGame=Game(root.Get("currentGame"));cache.BoostedGame=Game(root.Get("boostedGame"));
        foreach(var item in Array(root.Get("boosts")))if(item is not null)cache.Boosts.Add(Boost(item));
        foreach(var item in Array(root.Get("tournaments")))if(item is not null)cache.Tournaments.Add(Tournament(item));
        cache.CurrentTournament=root.Get("currentTournament") is {} current?Tournament(current):null;
        foreach(var item in Map(root.Get("achievements")))if(item.Value is not null)cache.Achievements.Add(Achievement(item.Value));
        // Native decoder does not restore boostValidation despite encoding it.
        // ARM0xb4f1c supplies100 to signed moddi3 before comparing its low
        // word with the legacy statsFilter (default25). Fresh init differs:
        // it explicitly disables stats rather than applying this fallback.
        cache.StatsEnable=root.Fields.ContainsKey("statsEnable")?root.Bool("statsEnable"):
            (cache.LocalUser?.Uid??0)%100L<(long)root.Int("statsFilter",25);
        return cache;

        T Model<T>(object raw,Func<NativeKeyedObject,T> make) where T:class
        {
            var obj=(NativeKeyedObject)raw;if(models.TryGetValue(obj,out var old))return (T)old;
            T model=make(obj);models.Add(obj,model);cache.ArchiveObjects.Add(model,obj);return model;
        }
        NativeBlitzUser? User(object? raw)=>raw is null?null:Model(raw,v=>
        {
            var user=new NativeBlitzUser{Uid=v.Long("uid"),Name=v.Get("name") as string,FirstName=v.Get("firstName") as string,
                LastName=v.Get("lastName") as string,Gender=v.Get("gender") as string,PicSquare=v.Get("picSquare") as string,
                ImageData=v.Get("imageData") as byte[],ImageSource=v.Get("imageSource"),Score=v.Int("score"),LocalScore=v.Int("localScore"),
                LocalScoreTournamentId=v.Int("localScoreTournamentId"),Xp=unchecked((ulong)v.Long("xp"))};
            if(v.Get("scrapbookMedals") is {} medals)
            {user.ScrapbookMedals=[];foreach(var item in Map(medals))if(item.Value is not null)user.ScrapbookMedals.Add(Convert.ToInt64(item.Key),Medal(item.Value));}
            return user;
        });
        NativeBlitzGameResult? Game(object? raw)=>raw is null?null:Model(raw,v=>new NativeBlitzGameResult
        {TournamentId=v.Int("tournamentId"),LifeCycle=v.Int("lifeCycle"),Score=v.Int("score"),Coins=v.Int("coins"),NewHigh=v.Bool("newHigh"),
            Medal=v.Get("medal") is {} medal?Medal(medal):null,MedalIsFresh=v.Bool("medalIsFresh"),StatsLine=v.Get("statsLine") as string});
        NativeBlitzMedal Medal(object raw)=>Model(raw,v=>new NativeBlitzMedal{Id=v.Get("id") is {} id?Convert.ToInt64(id):null,
            Count=v.Int("count"),OfflineCount=v.Int("offlineCount"),ModifiedDate=v.Int("modifiedDate")});
        NativeBlitzBoost Boost(object raw)=>Model(raw,v=>new NativeBlitzBoost{Id=v.Get("id") is {} id?Convert.ToInt64(id):null,
            Price=v.Int("price"),Recharge=v.Int("recharge"),Charges=v.Int("charges"),ChargesPurchasedLocal=v.Int("chargesPurchasedLocal"),ChargesUsedLocal=v.Int("chargesUsedLocal")});
        NativeBlitzTournament Tournament(object raw)=>Model(raw,v=>new NativeBlitzTournament(v.Int("id"),v.Int("start"),v.Int("end")));
        NativeBlitzAchievement Achievement(object raw)=>Model(raw,v=>new NativeBlitzAchievement(v.Get("id") is {} id?Convert.ToInt64(id):null,v.Int("scoreMin"),v.Int("scoreMax")));
    }
    private static IReadOnlyList<object?> Array(object? value)=>value is IReadOnlyList<object?> list?list:[];
    private static IEnumerable<KeyValuePair<object,object?>> Map(object? value)=>value is Dictionary<object,object?> map?map:[];
}
