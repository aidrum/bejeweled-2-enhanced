namespace Sexy;

public enum NativeOptionsPart {Back,Quit,Help,Scores,Restart,Legal,SoundLabel,SoundSlider,MusicLabel,MusicSlider,HintLabel,HintSwitch,Version}
public sealed record NativeOptionsLayoutCalls(Func<NativeOptionsPart,NativeUiWidget> Widget,
    Action<bool> SetVisible,Action<int,int> Resize,Func<double> GetMusicVolume,Func<double> GetSoundVolume,
    Action<NativeOptionsPart,double> SetSliderValue,Action<bool> SetMusicLabel,Func<int,bool> TutorialNeeded,
    Action<bool> SetHintChecked,Action SetVersionWhite,Func<string,int> MeasureText,
    Action SizeHintLabel,Action<NativeOptionsPart,bool> SetChildVisible,Action CopyScoresFrameToRestart);
public sealed record NativeOptionsTransitionCalls(Func<NativeOptionsPart,bool> IsVisible,
    Action<NativeOptionsPart,int,float,float> SlideButton,Action<NativeOptionsPart,int,float,float> SlideControl,
    Action<NativeOptionsPart,float,float> FadeButton,Action<NativeOptionsPart,float,float> FadeControl,
    Action<float,float> FadeVersion,Action<float> SetDuration,Func<NativeOptionsPart,bool>? HasPart=null);

public sealed class NativeOptionsScreen
{
    public NativeKeyInterpolator<float> Alpha {get;}=NativeKeyInterpolators.Float(); // +0xec
    public float OverlayAlpha; // +0x130
    public static bool IsBlitz(int state,int mode)=>state==5 && mode==9;
    // Complete 0x00013f28. Platform values, widget ownership and bitmap-font
    // metrics are services. All native layout helpers/ordering remain explicit.
    public static void Layout(int state,int mode,int direction,int width,int height,bool musicEnabled,NativeOptionsLayoutCalls c)
    {
        c.SetVisible(true);c.Resize(width,height);
        bool inGame=unchecked((uint)(state-4))<2,blitz=IsBlitz(state,mode);
        var bottom=new NativeSourceRect(10,unchecked(height-10),unchecked(width-20),0);
        var top=new NativeSourceRect(10,20,unchecked(width-20),0);
        c.SetSliderValue(NativeOptionsPart.MusicSlider,musicEnabled?c.GetMusicVolume():0);
        c.SetMusicLabel(musicEnabled);c.SetSliderValue(NativeOptionsPart.SoundSlider,c.GetSoundVolume());
        c.SetHintChecked(c.TutorialNeeded(6));
        NativeUiWidget W(NativeOptionsPart part)=>c.Widget(part);
        var version=W(NativeOptionsPart.Version);
        if(direction==1)
        {
            if(blitz)top=top with{Y=55};
            version.Move(unchecked(width-version.Rect.Width),unchecked(height-version.Rect.Height));c.SetVersionWhite();
            int labelWidth=unchecked(c.MeasureText("Game Music (off)")+10);
            NativeUiLayout.Row(W(NativeOptionsPart.SoundLabel),labelWidth,W(NativeOptionsPart.SoundSlider),ref top);
            NativeUiLayout.Row(W(NativeOptionsPart.MusicLabel),labelWidth,W(NativeOptionsPart.MusicSlider),ref top);
            NativeUiLayout.Row(W(NativeOptionsPart.HintLabel),unchecked(c.MeasureText("Boost Auto-Renew")+10),W(NativeOptionsPart.HintSwitch),ref top);
            NativeUiLayout.PairAbove(W(NativeOptionsPart.Back),W(NativeOptionsPart.Quit),ref bottom);
            top=top with{Y=174};int third=top.Width/3,buttonHeight=W(NativeOptionsPart.Help).Rect.Height;
            W(NativeOptionsPart.Legal).Resize(new(top.X,top.Y,third,buttonHeight));
            W(NativeOptionsPart.Scores).Resize(new(unchecked(top.X+third*2),top.Y,third,buttonHeight));
            W(NativeOptionsPart.Restart).Resize(new(unchecked(top.X+third*2),top.Y,third,buttonHeight));
            W(NativeOptionsPart.Help).Resize(new(unchecked(top.X+third),top.Y,third,W(NativeOptionsPart.Help).Rect.Height));
            if(!inGame){var back=W(NativeOptionsPart.Back);back.Move(unchecked(bottom.X+unchecked(bottom.Width-back.Rect.Width)/2),back.Rect.Y);}
        }
        else
        {
            if(blitz)top=top with{Y=85};
            version.Move(unchecked(width-version.Rect.Width),20);c.SetVersionWhite();c.SizeHintLabel();
            NativeUiLayout.Below(W(NativeOptionsPart.SoundLabel),ref top);NativeUiLayout.Below(W(NativeOptionsPart.SoundSlider),ref top);
            NativeUiLayout.Below(W(NativeOptionsPart.MusicLabel),ref top);NativeUiLayout.Below(W(NativeOptionsPart.MusicSlider),ref top);
            top=top with{Y=unchecked(top.Y+22)};
            NativeUiLayout.Row(W(NativeOptionsPart.HintLabel),(int)((float)W(NativeOptionsPart.HintLabel).Rect.Width*1.5f),W(NativeOptionsPart.HintSwitch),ref top);
            if(inGame)NativeUiLayout.PairAbove(W(NativeOptionsPart.Back),W(NativeOptionsPart.Quit),ref bottom);
            else NativeUiLayout.Above(W(NativeOptionsPart.Back),ref bottom);
            NativeUiLayout.PairAbove(W(NativeOptionsPart.Legal),W(NativeOptionsPart.Help),ref bottom);
            NativeUiLayout.Above(W(NativeOptionsPart.Scores),ref bottom);c.CopyScoresFrameToRestart();
        }
        c.SetChildVisible(NativeOptionsPart.Quit,inGame);c.SetChildVisible(NativeOptionsPart.Restart,blitz);
        c.SetChildVisible(NativeOptionsPart.Scores,!blitz);c.SetChildVisible(NativeOptionsPart.MusicLabel,!blitz);c.SetChildVisible(NativeOptionsPart.MusicSlider,!blitz);
    }

    // Complete 0x000136c4. Even though some child timings exceed the enclosing
    // .7 second transition, the native app coordinator still uses .7 seconds.
    public void Enter(int state,int mode,int direction,NativeOptionsTransitionCalls c)
    {
        bool blitz=IsBlitz(state,mode);Alpha.Clear();Alpha.SetKey(0,0,false,true);Alpha.SetKey(50,1,false,true);
        void Button(NativeOptionsPart p,int d,float s,float e){if(c.HasPart?.Invoke(p)!=false)c.SlideButton(p,d,s,e);}
        void Control(NativeOptionsPart p,int d,float s,float e)=>c.SlideControl(p,d,s,e);
        if(direction!=1)
        {
            Control(NativeOptionsPart.SoundLabel,2,.2f,.7f);Control(NativeOptionsPart.SoundSlider,2,.2f,.7f);
            if(!blitz){Control(NativeOptionsPart.MusicLabel,2,.125f,.625f);Control(NativeOptionsPart.MusicSlider,2,.125f,.625f);}
            Control(NativeOptionsPart.HintLabel,2,.075f,.575f);Control(NativeOptionsPart.HintSwitch,2,.075f,.575f);
            Button(c.IsVisible(NativeOptionsPart.Restart)?NativeOptionsPart.Restart:NativeOptionsPart.Scores,2,0,.425f);
            if(!c.IsVisible(NativeOptionsPart.Quit))
            {Button(NativeOptionsPart.Back,3,0,.425f);Button(NativeOptionsPart.Legal,1,0,.425f);Button(NativeOptionsPart.Help,0,0,.425f);}
            else
            {Button(NativeOptionsPart.Back,1,.3f,.8f);Button(NativeOptionsPart.Quit,0,.3f,.8f);Button(NativeOptionsPart.Legal,1,.2f,.7f);Button(NativeOptionsPart.Help,0,.2f,.7f);}
            c.FadeVersion(.4f,.7f);
        }
        else
        {
            Control(NativeOptionsPart.SoundLabel,1,0,.6f);Control(NativeOptionsPart.SoundSlider,0,0,.6f);
            if(!blitz){Control(NativeOptionsPart.MusicLabel,1,0,.6f);Control(NativeOptionsPart.MusicSlider,0,0,.6f);}
            Control(NativeOptionsPart.HintLabel,1,.4f,.6f);Control(NativeOptionsPart.HintSwitch,1,0,.6f);
            Button(NativeOptionsPart.Help,3,0,.55f);
            if(!c.IsVisible(NativeOptionsPart.Quit))Button(NativeOptionsPart.Back,3,.275f,.6f);
            else{Button(NativeOptionsPart.Back,1,.275f,.6f);Button(NativeOptionsPart.Quit,0,.275f,.6f);}
            Button(NativeOptionsPart.Legal,1,.2f,.55f);
            Button(c.IsVisible(NativeOptionsPart.Restart)?NativeOptionsPart.Restart:NativeOptionsPart.Scores,0,.2f,.55f);
            c.FadeVersion(.4f,.6f);
        }
        c.SetDuration(.7f);
    }
    // Complete0x00013a88; the Blitz subclass has a null Scores pointer.
    public void Exit(int state,int mode,NativeOptionsTransitionCalls c)
    {
        bool blitz=IsBlitz(state,mode);Alpha.Clear();Alpha.SetKey(0,1,false,true);Alpha.SetKey(25,0,false,true);
        foreach(var p in new[]{NativeOptionsPart.Back,NativeOptionsPart.Legal,NativeOptionsPart.Quit,NativeOptionsPart.Help,NativeOptionsPart.Scores,NativeOptionsPart.Restart})if(c.HasPart?.Invoke(p)!=false)c.FadeButton(p,0,.25f);
        c.FadeControl(NativeOptionsPart.SoundLabel,0,.25f);c.FadeControl(NativeOptionsPart.SoundSlider,0,.25f);
        if(!blitz){c.FadeControl(NativeOptionsPart.MusicLabel,0,.25f);c.FadeControl(NativeOptionsPart.MusicSlider,0,.25f);}
        c.FadeControl(NativeOptionsPart.HintLabel,0,.25f);c.FadeControl(NativeOptionsPart.HintSwitch,0,.25f);c.FadeControl(NativeOptionsPart.Version,0,.25f);c.SetDuration(.25f);
    }
    // The alpha portion of native Update 0x000130b8, after InterfaceWidget.Update.
    public void UpdateAlpha(int tick,int start,int end){if(tick<=end)OverlayAlpha=Alpha.Tick(unchecked(tick-start));}
}
