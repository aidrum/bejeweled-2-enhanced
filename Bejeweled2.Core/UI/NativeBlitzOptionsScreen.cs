namespace Sexy;

public sealed record NativeBlitzOptionsLayoutCalls(NativeOptionsLayoutCalls Common,NativeUiWidget BoostLabel,
    NativeUiWidget BoostSwitch,NativeUiWidget Description,Action SizeBoostLabel,Action<bool> SetBoostChecked,
    int CheckWidth,int CheckHeight,int TinyLineSpacing,Action ComposeDescription);

// Blitz OptionsDialog subclass: constructor0x100d48, layout0x100020.
// Repeated landscape layouts are deliberate; both occur in the ARM body.
public static class NativeBlitzOptionsScreen
{
    public const string BoostLabel="Boost Auto-Renew";
    public const string Description="Boosts will automatically be renewed for current Boost prices once all 3 charges have been used.";
    // Subclass0xff940, after the shared0x136c4 body. Extra ids: description,
    // boost label, boost checkbox. The .035f constant is native word0xffa24.
    public static void Enter(NativeOptionsScreen model,int state,int mode,int direction,NativeOptionsTransitionCalls c,
        Action<int,int,float,float> slide)
    {
        model.Enter(state,mode,direction,c);
        if(direction!=1)
        {
            slide(0,2,.035f,.5f);
            if(!c.IsVisible(NativeOptionsPart.Quit))c.SlideButton(NativeOptionsPart.Back,0,0,.425f);
            slide(1,2,.035f,.5f);slide(2,2,.035f,.5f);
        }
        else
        {
            slide(0,0,0,.6f);
            if(!c.IsVisible(NativeOptionsPart.Quit))c.SlideButton(NativeOptionsPart.Back,0,.2f,.55f);
            slide(1,0,0,.6f);slide(2,0,.125f,.6f);
        }
    }
    public static void Exit(NativeOptionsScreen model,int state,int mode,NativeOptionsTransitionCalls c,Action<int,float,float> fade)
    {
        model.Exit(state,mode,c);fade(0,0,.25f);fade(1,0,.25f);fade(2,0,.25f); //0xff8fc.
    }
    public static void Layout(int state,int mode,int direction,int width,int height,bool musicEnabled,bool boostRenew,NativeBlitzOptionsLayoutCalls b)
    {
        var c=b.Common;c.Resize(width,height);
        bool inGame=unchecked((uint)(state-4))<2,blitz=NativeOptionsScreen.IsBlitz(state,mode);
        var top=new NativeSourceRect(10,20,width-20,0);var bottom=new NativeSourceRect(10,height-10,width-20,0);
        c.SetSliderValue(NativeOptionsPart.MusicSlider,musicEnabled?c.GetMusicVolume():0);c.SetMusicLabel(musicEnabled);
        c.SetSliderValue(NativeOptionsPart.SoundSlider,c.GetSoundVolume());c.SetHintChecked(c.TutorialNeeded(6));b.SetBoostChecked(boostRenew);
        NativeUiWidget W(NativeOptionsPart p)=>c.Widget(p);
        var version=W(NativeOptionsPart.Version);
        if(direction!=1)
        {
            if(blitz)top=top with{Y=85};
            version.Move(width-version.Rect.Width,20);c.SetVersionWhite();c.SizeHintLabel();b.SizeBoostLabel();
            NativeUiLayout.Below(W(NativeOptionsPart.SoundLabel),ref top);NativeUiLayout.Below(W(NativeOptionsPart.SoundSlider),ref top);
            NativeUiLayout.Below(W(NativeOptionsPart.MusicLabel),ref top);NativeUiLayout.Below(W(NativeOptionsPart.MusicSlider),ref top);
            W(NativeOptionsPart.HintLabel).Move(10,190);W(NativeOptionsPart.HintSwitch).Resize(new(width-40,190,b.CheckWidth,b.CheckHeight));
            b.BoostLabel.Move(10,230);b.BoostSwitch.Resize(new(width-40,230,b.CheckWidth,b.CheckHeight));
            b.Description.Resize(new(10,252,290,b.TinyLineSpacing*2));b.ComposeDescription();
            if(inGame)NativeUiLayout.PairAbove(W(NativeOptionsPart.Back),W(NativeOptionsPart.Quit),ref bottom);
            else NativeUiLayout.Above(W(NativeOptionsPart.Back),ref bottom);
            if(blitz)NativeUiLayout.PairAbove(W(NativeOptionsPart.Legal),W(NativeOptionsPart.Help),ref bottom);
            else {NativeUiLayout.Above(W(NativeOptionsPart.Legal),ref bottom);NativeUiLayout.Above(W(NativeOptionsPart.Help),ref bottom);}
            NativeUiLayout.Above(W(NativeOptionsPart.Restart),ref bottom);
        }
        else
        {
            if(blitz)top=top with{Y=55};
            version.Move(width-version.Rect.Width,height-version.Rect.Height);c.SetVersionWhite();
            int labelWidth=c.MeasureText("Game Music (off)")+10;
            NativeUiLayout.Row(W(NativeOptionsPart.SoundLabel),labelWidth,W(NativeOptionsPart.SoundSlider),ref top);
            NativeUiLayout.Row(W(NativeOptionsPart.MusicLabel),labelWidth,W(NativeOptionsPart.MusicSlider),ref top);
            int savedY=top.Y,boostWidth=c.MeasureText(BoostLabel)+10;
            NativeUiLayout.Row(W(NativeOptionsPart.HintLabel),boostWidth,W(NativeOptionsPart.HintSwitch),ref top);
            var right=new NativeSourceRect(top.X+(top.Width>>1),savedY,top.Width,top.Height);
            NativeUiLayout.Row(b.BoostLabel,boostWidth,b.BoostSwitch,ref right);
            NativeUiLayout.PairAbove(W(NativeOptionsPart.Back),W(NativeOptionsPart.Quit),ref bottom);
            int third=top.Width/3,buttonHeight=W(NativeOptionsPart.Help).Rect.Height;
            W(NativeOptionsPart.Legal).Resize(new(top.X,174,third,buttonHeight));
            W(NativeOptionsPart.Restart).Resize(new(top.X+third*2,174,third,buttonHeight));
            W(NativeOptionsPart.Help).Resize(new(top.X+third,174,third,buttonHeight));
            top=new(10,125,width-20,0);bottom=new(10,height-10,width-20,0);right=new(10+((width-20)>>1),125,width-20,0);
            boostWidth=c.MeasureText(BoostLabel)+30;
            NativeUiLayout.Row(W(NativeOptionsPart.HintLabel),boostWidth,W(NativeOptionsPart.HintSwitch),ref top);
            NativeUiLayout.Row(b.BoostLabel,boostWidth,b.BoostSwitch,ref right);
            NativeUiLayout.PairAbove(W(NativeOptionsPart.Back),W(NativeOptionsPart.Quit),ref bottom);
            int y=inGame?200:230;third=top.Width/3;
            if(!inGame)W(NativeOptionsPart.Back).Resize(new(top.X+third*2,y,third,buttonHeight));
            W(NativeOptionsPart.Legal).Resize(new(top.X,y,third,buttonHeight));
            W(NativeOptionsPart.Restart).Resize(new(top.X+third*2,y,third,buttonHeight));
            W(NativeOptionsPart.Help).Resize(new(top.X+third,y,third,buttonHeight));
            b.Description.Resize(new(240,149,200,b.TinyLineSpacing*3));b.ComposeDescription();
        }
        c.SetChildVisible(NativeOptionsPart.Quit,inGame);c.SetChildVisible(NativeOptionsPart.Restart,blitz);
        c.SetChildVisible(NativeOptionsPart.MusicLabel,!blitz);c.SetChildVisible(NativeOptionsPart.MusicSlider,!blitz);
    }
}
