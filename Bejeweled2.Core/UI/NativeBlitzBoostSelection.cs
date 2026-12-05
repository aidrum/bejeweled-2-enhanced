namespace Sexy;

// Original selector0xf9428/0xf9bc8/0xf9bdc/0xf9c7c and refresh0xf9e70.
public sealed class NativeBlitzBoostSelection
{
    public sealed class Card
    {
        public int Id=-1;
        public float Current,Target;
        public bool Pending; // Selection awaiting purchase, not owned charges.
        public void Set(int value,bool immediate=false){Target=value;if(immediate)Current=value;}
        public void Update(bool slot)
        {
            // Buy0x56178/sell0x560ec: literal0x3e19999a is0.15f.
            if(Current<Target)Current=Math.Min(Current+.15f,Target);
            else if(Current>Target)Current=Math.Max(Current-.15f,Target);
            if(slot&&Current==0)Id=-1;
        }
    }
    public Card[] Cards {get;}=Enumerable.Range(0,5).Select(i=>new Card{Id=i}).ToArray();
    public Card[] Slots {get;}=Enumerable.Range(0,3).Select(_=>new Card()).ToArray();
    public int Count=>Slots.Count(s=>s.Id!=-1);
    public void Load(Func<int,int> charges)
    {
        foreach(var slot in Slots){slot.Id=-1;slot.Pending=false;slot.Set(0,true);}
        foreach(var card in Cards)
        {
            int value=charges(card.Id);bool use=value>0&&Count<3;card.Set(use?value:0,true);
            if(use){var slot=Slots.First(s=>s.Id==-1);slot.Id=card.Id;slot.Set(value,true);}
        }
    }
    public bool Toggle(int id)
    {
        if(unchecked((uint)id)>=5)return false;
        var card=Cards[id];if(card.Current!=card.Target)return false;
        var existing=Slots.FirstOrDefault(s=>s.Id==id);
        // CanSell0xf9d6c only accepts a full three-charge selection. A boost
        // that has already been used must run out before it can be replaced.
        if(existing is not null){if((int)existing.Current!=3)return false;card.Set(0);existing.Set(0);existing.Pending=false;return true;}
        var empty=Slots.FirstOrDefault(s=>s.Id==-1);if(empty is null)return false;
        card.Set(3);empty.Id=id;empty.Pending=true;empty.Set(3);return true;
    }
    public void Refresh(Func<int,int> charges,Func<int,int> recharge,bool autoRenew,Func<int,bool> renew)
    {
        foreach(var slot in Slots)
        {
            if(slot.Id<0)continue;
            int left=charges(slot.Id);
            if(left>0){slot.Pending=false;slot.Set(left,true);}
            else if(slot.Target>0&&(slot.Pending||autoRenew)){slot.Pending=true;slot.Set(recharge(slot.Id),true);}
            else{slot.Id=-1;slot.Pending=false;slot.Set(0,true);}
        }
        // Native refresh gives existing inventory precedence over pending
        // purchases. It also restores exhausted Auto-Renew slots on startup.
        for(int id=0;id<5;id++)
        {
            int left=charges(id);if(left<=0&&!renew(id)||Slots.Any(s=>s.Id==id))continue;
            var slot=Slots.FirstOrDefault(s=>s.Id<0)??(left>0?Slots.FirstOrDefault(s=>s.Pending):null);
            if(slot is null)continue;
            slot.Id=id;slot.Pending=left<=0;slot.Set(left>0?left:recharge(id),true);
        }
        foreach(var card in Cards)card.Set((int)(Slots.FirstOrDefault(s=>s.Id==card.Id)?.Target??0),true);
    }
    public void Update(){foreach(var c in Cards)c.Update(false);foreach(var s in Slots)s.Update(true);}
}
