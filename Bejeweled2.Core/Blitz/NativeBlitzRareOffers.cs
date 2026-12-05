namespace Sexy;

// Extension source: iOS1.5.5 ARMv7, separate from the pinned1.5.2 rules.
public enum BlitzRareGem { None=0,Moonstone=5,Catseye=6,PhoenixPrism=7 }

public sealed class NativeBlitzRareOffers
{
    // BlitzCache::init0x9eb7c. Server-populated catalog weights remain a
    // caller input; they are not inferred from the gameplay translation.
    public int ChanceMin,ChanceMax=20,DelayThreshold,DelayCounter;
    public BlitzRareGem Owned,LastOffered;
    // BlitzCache::rareGemAvailable0x97c38 tests only this signed comparison.
    public bool Available=>DelayThreshold<=DelayCounter;

    // BlitzCache::generateNewRareGemThreshold0x9f5d0 calls Sexy::Rand (the
    // process/global MT), whereas RareGemDiceRoll below calls libc random.
    public void GenerateThreshold(Func<int> rand)
    {
        DelayCounter=0;
        DelayThreshold=unchecked(ChanceMin+rand()%unchecked(ChanceMax-ChanceMin));
    }
    // FacebookImpl::GetRaregemTurnToGenerate0xa1330.
    public int TurnsToGenerate()=>unchecked(DelayThreshold-DelayCounter);
    // FacebookImpl::SpawnRaregemImmediately0xa151c uses -1 for BOTH fields.
    public void SpawnImmediately(){DelayThreshold=-1;DelayCounter=-1;}
    // endGame0xa8af0 reaches0xa9210 only on a completed game. Abandonment
    // branches directly to0xa92c4 and does not advance the offer counter.
    public void CompleteGame(bool completed)
    {if(completed)DelayCounter=unchecked(DelayCounter+1);}
    // DestroyRareGem0xa13f8 clears the last offer, not the owned gem.
    public void DestroyOffer(Func<int> rand)
    {LastOffered=BlitzRareGem.None;GenerateThreshold(rand);}
    // HarvestRareGem0xa1428. A failed purchase leaves ownership, the offer,
    // threshold and RNG untouched; success performs native cleanup.
    public bool Harvest(BlitzRareGem gem,Func<bool> purchase,Func<int> rand)
    {if(!purchase())return false;Owned=gem;DestroyOffer(rand);return true;}
    // FacebookImpl::RareGemDiceRoll0xa32b8 expands each of catalog entries
    //5..7 by its integer weight, then chooses libc random()%vector.size().
    // Negative weights append nothing, as in the original signed loop.
    public BlitzRareGem DiceRoll(Func<int,int> weight,Func<uint> random)
    {
        var choices=new List<BlitzRareGem>();
        for(int id=5;id<8;id++)for(int i=0,count=weight(id);i<count;i++)choices.Add((BlitzRareGem)id);
        LastOffered=choices[(int)(random()%(uint)choices.Count)];
        return LastOffered;
    }
}
