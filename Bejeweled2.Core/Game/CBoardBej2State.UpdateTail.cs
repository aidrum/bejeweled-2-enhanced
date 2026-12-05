namespace Sexy;

public sealed partial class CBoardBej2State
{
    // Legacy inferred name HintRow is the pending puzzle/pod ID: PC+0x1908,
    // selected in0x5a9485 and loaded at zero opacity in0x5ab4d7.
    public int HintRow=-1,HintFadeDelay,UndoDialogDelay; // +0xe28,+0xe2c,+0xe34
    public float GemShowPercent=1f; // +0x1b4
    public float SelectionFade,SelectionReturnFade; // +0xe60,+0xe64
    public bool FallingBackdropParticles; // +0x3a5c
    public int ProfilePlayedTicks; // GameApp::profile +0x9c

    // DoUpdate 0x0007f210..0x0007f2fc with out-of-line hint, dialog and
    // particle branches. UI construction remains a host service.
    public void UpdateTail(Action completeHint,Action showUndoDialog)
    {
        if(HintRow==-1)GemShowPercent=Math.Min(GemShowPercent+.05f,1f);
        else
        {
            GemShowPercent-=.05f;
            if(GemShowPercent<=0f)
            {
                GemShowPercent=0f;
                if(HintFadeDelay==0)completeHint();
            }
            if(HintFadeDelay>0)HintFadeDelay=unchecked(HintFadeDelay-1);
        }
        if(UndoDialogDelay>0)
        {
            UndoDialogDelay=unchecked(UndoDialogDelay-1);
            if(UndoDialogDelay==0)showUndoDialog();
        }
        SelectionFade=Math.Max(SelectionFade-.06f,0f);
        if(SelectionFade<=0f && GameState==1)SelectionReturnFade=Math.Min(SelectionReturnFade+.06f,1f);
        if(FallingBackdropParticles && (GlobalRandom.Next()&1)==0)
        {
            var particle=CEffectState.CreateParticle();particle.Int(0,5);
            particle.Float(0x14,GlobalRandom.Next()%1024);particle.Float(0x18,-2f);particle.Float(0x64,0f);
            particle.Float(0x2c,(float)((double)GetEffectRandomFloat()*.25+.5));
            Particles.Add(particle);
        }
        if(PowerActive){SoundEvents.Add(new("SOUND_BOMB_EXPLODE",0));PowerActive=false;}
        ProfilePlayedTicks=unchecked(ProfilePlayedTicks+1);
    }
}
