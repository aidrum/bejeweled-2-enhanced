namespace Sexy;

public sealed partial class CBoardBej2State
{
    public int LastVoiceTier,VoiceCooldown,LastBasicVoiceTick; // +0x34ec,+0x34f4,+0x34f8

    // DoUpdate 0x0007db78 region 0x0007f1c8–0x0007f210, including out-of-line
    // voice/text branches. Eligibility is native 0x00060d50. Preserve the
    // pending-tier consumption even when the basic voice is still throttled.
    public void UpdateChainVoice()
    {
        if(VoiceCooldown>0)VoiceCooldown=unchecked(VoiceCooldown-1);
        else if(CanPlayChainVoice() && LastVoiceTier<MatchVoiceTier)
        {
            LastVoiceTier=MatchVoiceTier;
            if(MatchVoiceTier==1)
            {
                if(unchecked(Tick-LastBasicVoiceTick)>11999)
                {
                    SoundEvents.Add(new("SOUND_GOOD",0));VoiceCooldown=100;LastBasicVoiceTick=Tick;
                }
            }
            else if(MatchVoiceTier==2)
            {
                BoardTextRequests.Add(new("EXCELLENT",TimedMode?0:80));SoundEvents.Add(new("SOUND_EXCELLENT",0));VoiceCooldown=120;
            }
            else
            {
                if(!TimedMode)BoardTextRequests.Add(new("INCREDIBLE",80));
                SoundEvents.Add(new("SOUND_INCREDIBLE",0));VoiceCooldown=150;
            }
        }
        if(MatchVoiceTier==LastVoiceTier && GameState==1){LastVoiceTier=0;MatchVoiceTier=0;}
    }
}
