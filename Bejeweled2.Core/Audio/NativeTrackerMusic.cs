namespace Sexy;

// FMOD services are isolated from the translated controller. Handles are opaque
// 32-bit identities, allowing a host mixer to replace FMOD without changing cues.
public sealed record NativeTrackerMusicCalls(Func<int,int> CreatePausedChannel,
    Action<int,int> SeekOrder,Action<int> SetEndCallback,Action<int> SetUserData,
    Action<int,int> SetGroup,Action<int,float> SetGroupVolume,Action<int,int> SetLoopCount,
    Action<int,bool> SetPaused,Action<int> StopChannel,Action Pump);

public sealed class NativeTrackerMusic
{
    public bool Enabled; // +0x0c
    public int Channel,Group; // +0x14/+0x18
    public Dictionary<int,int> Songs {get;}=[];
    public int CurrentSound,CurrentOrder,PendingSound,PendingOrder; // +0x34..40
    public bool PendingLoop; public float PendingFadeIn; // +0x44/+0x48
    public int RequestedId=-1,RequestedOrder; public bool RequestedLoop; public float RequestedFadeIn;
    public double Volume,QueueVolume,VolumeStep,VolumeTarget; // +0x5c/+0x64/+0x6c/+0x74

    // Complete 0x001991a0. The request is retained even while disabled or when
    // the song lookup fails. Same sound at a different order must restart.
    public void Play(int id,int order,float fadeOut,float fadeIn,bool loop,NativeTrackerMusicCalls calls)
    {
        RequestedOrder=order;RequestedId=id;RequestedFadeIn=fadeIn;RequestedLoop=loop;
        if(!Enabled)return;
        Songs.TryGetValue(id,out int sound);
        if(CurrentSound==sound && RequestedOrder==CurrentOrder)return;
        if(CurrentSound==0)
        {
            VolumeTarget=Volume;QueueVolume=0;
            VolumeStep=(Volume/(double)fadeIn)/100.0;
            Start(sound,order,loop,calls);return;
        }
        PendingSound=sound;PendingOrder=order;PendingLoop=loop;PendingFadeIn=fadeIn;
        if(QueueVolume<=0){calls.StopChannel(Channel);CurrentSound=0;return;}
        VolumeTarget=0;VolumeStep=((0.0-QueueVolume)/(double)fadeOut)/100.0;
    }

    // Complete 0x001987a8. Native channel start is paused until the order,
    // callback, group, volume and loop count have all been installed.
    private void Start(int sound,int order,bool loop,NativeTrackerMusicCalls calls)
    {
        int channel=calls.CreatePausedChannel(sound);
        if(channel==0)return;
        Channel=channel;CurrentSound=sound;CurrentOrder=order;
        if(order>0)calls.SeekOrder(Channel,order);
        calls.SetEndCallback(Channel);calls.SetUserData(Channel);calls.SetGroup(Channel,Group);
        calls.SetGroupVolume(Group,(float)QueueVolume);
        calls.SetLoopCount(Channel,loop?-1:0);calls.SetPaused(Channel,false);
    }

    // Complete 0x00199324 (vtable +0x68). In particular, the original negative
    // fade branch at 0x199434 stores VolumeTarget, not the accumulated volume.
    // Preserve this behavior and the strict comparison at either endpoint.
    public void Update(NativeTrackerMusicCalls calls)
    {
        calls.Pump();if(!Enabled)return;
        if(CurrentSound!=0)
        {
            double next=VolumeStep+QueueVolume;
            if(VolumeStep>0)
            {
                if(next>VolumeTarget){VolumeStep=0;next=VolumeTarget;}
                QueueVolume=next;
                if(Group!=0)calls.SetGroupVolume(Group,(float)next);
            }
            else if(VolumeStep<0)
            {
                if(next<VolumeTarget){VolumeStep=0;calls.StopChannel(Channel);CurrentSound=0;}
                else{QueueVolume=VolumeTarget;if(Group!=0)calls.SetGroupVolume(Group,(float)VolumeTarget);}
            }
            if(!Enabled || CurrentSound!=0)return;
        }
        if(PendingSound==0)return;
        VolumeTarget=Volume;QueueVolume=0;VolumeStep=(Volume/(double)PendingFadeIn)/100.0;
        Start(PendingSound,PendingOrder,PendingLoop,calls);PendingSound=0;
    }

    // Complete 0x00198c0c. PendingSound is deliberately retained by Stop.
    public void Stop(float fadeOut,NativeTrackerMusicCalls calls)
    {
        RequestedId=-1;if(CurrentSound==0)return;
        if(QueueVolume>0){VolumeTarget=0;VolumeStep=((0.0-QueueVolume)/(double)fadeOut)/100.0;return;}
        calls.StopChannel(Channel);CurrentSound=0;
    }
    // 0x00198bd4: changing volume also replaces the in-progress queue volume.
    public void SetVolume(float volume,NativeTrackerMusicCalls calls)
    {
        Volume=volume;QueueVolume=volume;
        if(CurrentSound!=0 && Group!=0)calls.SetGroupVolume(Group,volume);
    }
    // 0x001988ac / 0x00198880; this does not stop the controller's fade ticks.
    public void SetPaused(bool paused,NativeTrackerMusicCalls calls)
    {if(CurrentSound!=0 && Channel!=0)calls.SetPaused(Channel,paused);}
    // 0x00198b3c queries the current native sound identity, not channel status.
    public bool IsPlaying(int id)=>Songs.TryGetValue(id,out int sound)&&CurrentSound!=0&&sound==CurrentSound;
}
