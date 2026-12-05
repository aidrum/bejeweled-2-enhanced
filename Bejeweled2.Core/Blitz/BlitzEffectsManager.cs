namespace Sexy;

// Native EffectsManager0xaed2c, size0xc0. The signed-key multimap owns effects;
// equal keys retain insertion order (native insert_equal0xaf0cc). Raw pointers
// and tree balancing use managed ownership, with counter+0xac retained.
public sealed partial class BlitzEffectsManagerState
{
    private sealed class Entry(int key,BlitzEffectData effect)
    {public int Key {get;}=key;public BlitzEffectData Effect {get;}=effect;}
    private readonly List<Entry> entries=[];
    public CEffectState Storage {get;}=new(0xc0);
    public CBoardBej3State? Board {get;private set;}
    public object? HeightImage {get;set;} // +0xb4, external image ownership.
    public IEnumerable<BlitzEffectData> Effects=>entries.Select(entry=>entry.Effect);
    public IEnumerable<KeyValuePair<int,BlitzEffectData>> Entries=>entries.Select(entry=>new KeyValuePair<int,BlitzEffectData>(entry.Key,entry.Effect));

    // Successful derived constructor after InterfaceWidget0x46320. Header
    // self-pointers normalize to zero; padding/unassigned bytes are retained.
    public void ConstructNative(CBoardBej3State board,Action<BlitzEffectsManagerState> initializeInterface)
    {
        initializeInterface(this);Board=board;entries.Clear();HeightImage=null;
        for(int offset=0x9c;offset<=0xac;offset+=4)Storage.Int(offset,0);
        Storage.Float(0xbc,1f);Storage.Byte(0xb0,0);Storage.Byte(0xb1,0);Storage.Byte(0xb3,0);
        Storage.Int(0x28,0);Storage.Int(0x24,0);Storage.Byte(0x35,0);Storage.Byte(0x49,0);
        Storage.Int(0xb4,0);Storage.Byte(0xb8,0);Storage.Byte(0xb9,0);Storage.Byte(0x34,1);Storage.Byte(0xba,0);
    }

    // Complete AddEffect0xae204: insert using the effect's current type, then
    // assign its manager. A later type change does not change the stored key.
    public void AddNative(BlitzEffectData effect)
    {
        int key=effect.Storage.Int(0),index=0;
        while(index<entries.Count&&entries[index].Key<=key)index++;
        entries.Insert(index,new(key,effect));Storage.Int(0xac,unchecked(Storage.Int(0xac)+1));effect.Manager=this;
    }

    // Complete Update0xae830 including base Widget0x169d44 ->0x16aec4.
    // The app dimensions are native app+0x30/+0x34, not Live board dimensions.
    // Type1's target update body is empty; do not import Live's custom Update.
    public void UpdateNative(NativePoint appSize,MTRand global,Action markDirty,Action<object> destroyImage)
    {
        Storage.Int(0x20,unchecked(Storage.Int(0x20)+1));Storage.Byte(0xb3,1);
        Storage.Int(0x2c,appSize.X);Storage.Int(0x30,appSize.Y);
        Entry? current=entries.FirstOrDefault();
        while(current is not null)
        {
            var effect=current.Effect;var p=effect.Storage;int type=p.Int(0),tick=Storage.Int(0x20);
            if(type!=1)
            {
                int divisor=p.Int(0x16c),step=divisor==0?1:divisor;float duration=step;
                float dx=p.Float(0x14),dy=p.Float(0x18),dz=p.Float(0x1c);
                p.Float(8,p.Float(8)+dx/duration);p.Float(0xc,p.Float(0xc)+dy/duration);p.Float(0x10,p.Float(0x10)+dz/duration);
                if(Remainder(tick,step)==0)
                {
                    p.Float(0x14,dx*p.Float(0x24));p.Float(0x18,(dy+p.Float(0x30))*p.Float(0x28));p.Float(0x1c,dz*p.Float(0x2c));
                    if((p.Int(0x190)&4)!=0&&p.Float(0x38)>0f)
                    {float delay=p.Float(0x38)-.01f;p.Float(0x38,delay<=0f?0f:delay);}
                    else {p.Float(0x44,p.Float(0x44)+p.Float(0x48));p.Float(0x50,p.Float(0x50)+p.Float(0x54));}
                }
                switch(type)
                {
                    case 0:
                        if(p.Float(0x38)>0f)p.Float(0x38,p.Float(0x38)-1f);
                        else if((tick&1)==0)
                        {p.Int(0x34,unchecked(p.Int(0x34)+1));markDirty();if(p.Int(0x34)==20)p.Byte(0x194,1);}
                        break;
                    case 2:
                        if((tick&1)==0)p.Int(0x34,Remainder(unchecked(p.Int(0x34)+1),40));
                        p.Float(0x14,p.Float(0x14)*p.Float(0x40));p.Float(0x18,p.Float(0x18)*p.Float(0x40));
                        p.Float(0x80,p.Float(0x80)+p.Float(0x84));p.Float(0x17c,p.Float(0x17c)+p.Float(0x184));p.Float(0x180,p.Float(0x180)+p.Float(0x188));
                        break;
                    case 3:
                        p.Float(0x14,p.Float(0x14)*.98f);p.Float(0x18,p.Float(0x18)*.98f);
                        // This second modulo uses the raw divisor, even zero.
                        if(Remainder(tick,p.Int(0x16c))==0)p.Int(0x34,Remainder(unchecked(p.Int(0x34)+1),40));
                        if(p.Int(0x34)==14)p.Byte(0x194,1);
                        break;
                    case 4:p.Float(0x44,unchecked((int)global.Next())%5==0?1f:.25f);break;
                }
                float scale=p.Float(0x50);
                if(scale<p.Float(0x58)){p.Float(0x50,p.Float(0x58));p.Byte(0x194,1);}
                else if(scale>p.Float(0x5c)){p.Float(0x50,p.Float(0x5c));if((p.Int(0x190)&1)!=0)p.Float(0x54,-p.Float(0x54));}
                float alpha=p.Float(0x44);
                if(alpha>p.Float(0x4c)){p.Float(0x44,p.Float(0x4c));if((p.Int(0x190)&2)!=0)p.Float(0x48,-p.Float(0x48));else p.Byte(0x194,1);}
                else if(alpha<=0f)p.Byte(0x194,1); // Native BHI retains unordered.
                if(effect.CurveAt(0x90).HasBeenTriggered())p.Byte(0x194,1);
                if(effect.CurveAt(0xfc).HasBeenTriggered())p.Byte(0x194,1);
            }
            int index=entries.IndexOf(current);Entry? next=index+1<entries.Count?entries[index+1]:null;
            if(p.Byte(0x194)!=0)
            {Free(effect,destroyImage);entries.Remove(current);Storage.Int(0xac,unchecked(Storage.Int(0xac)-1));}
            current=next;
        }
    }

    // Clear0xaec64 destroys owned effect images in multimap iteration order.
    // Effect structs have no extra destructor/Live pooling step in this target.
    public void ClearNative(Action<object> destroyImage)
    {foreach(var entry in entries)Free(entry.Effect,destroyImage);entries.Clear();Storage.Int(0xac,0);}
    public void DestroyNative(Action<object> destroyImage,Action destroyInterface)
    {ClearNative(destroyImage);HeightImage=null;destroyInterface();} //0xaef54/0xaedd0.
    private static void Free(BlitzEffectData effect,Action<object> destroyImage)
    {if(effect.Storage.Byte(0x19c)!=0&&effect.Image is {} image)destroyImage(image);}
    private static int Remainder(int value,int divisor)=>unchecked((int)((long)value%divisor));
}
