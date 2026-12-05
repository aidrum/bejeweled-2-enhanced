namespace Sexy;

public sealed partial class Bejeweled2App
{
    private readonly OriginalBlitzRareStore rareStore;
    public NativeBlitzRareOffers RareOffers {get;}
    private OriginalBlitzRareOffer? rareOffer;
    private static readonly NativeCatseyeProcess catseyeProcess=new();
    private static readonly NativePhoenixPrestigeProcess phoenixProcess=new();
    internal NativeCatseyeProcess CatseyeProcess=>catseyeProcess;
    internal NativePhoenixPrestigeProcess PhoenixProcess=>phoenixProcess;
    private static int RareRand()=>(int)NativeRandomSources.Process.Global.Next();

    // LeaderboardWidget::StartGame 1.5.5 0x3a7f4. Retired share/coin
    // purchase services use the user's local coin catalog. Offers still
    // precede the normal boost-selection screen.
    public void BeginBlitzSelection(Action continueToBoosts)
    {
        if(rareOffer is not null)return;
        if(RareOffers.Owned!=BlitzRareGem.None||!RareOffers.Available){continueToBoosts();return;}
        var gem=RareOffers.LastOffered;
        if(gem==BlitzRareGem.None)
        {
            // User-approved offline catalog: equal positive weights. The
            // original libc stream, separate from both MT streams, picks it.
            gem=RareOffers.DiceRoll(_=>1,()=>unchecked((uint)NativeRandomSources.Process.Libc.Next()));
            rareStore.Write(RareOffers);
        }
        rareOffer=new(this,gem,accepted=>
        {
            rareOffer=null;
            if(!accepted)RareOffers.DestroyOffer(RareRand);
            rareStore.Write(RareOffers);continueToBoosts();
        });
        rareOffer.Present();
    }
    internal bool TryHarvestRareGem(BlitzRareGem gem)
    {
        if(RareOffers.Owned!=BlitzRareGem.None||!RareOffers.Harvest(gem,()=>BlitzFeatures.PurchaseRareGem(gem),RareRand))return false;
        rareStore.Write(RareOffers);SaveProfile();BlitzCalls().NotifyBalance(BlitzAccount.AvailableCoins());return true;
    }
    internal NativeBlitzRareState? CreateRareRound()
    {
        var gem=RareOffers.Owned;if(gem==BlitzRareGem.None)return null;
        return new(gem,RareRand,BlitzRareResources.Sound,()=>
        {RareOffers.Owned=BlitzRareGem.None;rareStore.Write(RareOffers);});
    }
    internal void SubmitBlitzRound(BlitzRoundSubmission submission,NativeBlitzAccountCalls account)
    {
        BlitzAccount.Submit(submission,account);RareOffers.CompleteGame(submission.Flag!=0);
        if(submission.Flag==0){RareOffers.Owned=BlitzRareGem.None;RareOffers.LastOffered=BlitzRareGem.None;}
        rareStore.Write(RareOffers);
    }
}
