namespace Sexy;

public sealed record NativeMainMenuLayoutCalls(Action<bool> SetVisible,Action<int,int> Resize,
    Action<int> SetLogoLayout,Action<bool> SetContentBadge,Action<int,int> MoveLogo,
    Action<int,int,int> CenterControl,Func<int,bool> TutorialNeeded);
public sealed record NativeMainMenuTransitionCalls(Action<int,float,float> SlideLogo,
    Action<int,int,float,float> SlideControl,Action<float,float> FadeLogo,
    Action<int,float,float> FadeControl,Action<float> SetDuration,Action<string> PlayMusic);
public sealed record NativeMainMenuActionCalls(Action<MobileGameMode> SetMode,Action OpenBoardOrResume,
    Action OpenBlitz,Action<int> MarkTutorialSeen,Action<int> SetAppState);

// The iOS MainMenu is a direct mode selector. Live's later PlayMenu and its
// achievements/trial flow are not substituted for the target's menu.
public static class NativeMainMenu
{
    public static readonly string[] ModeLabels=["CLASSIC","ACTION","ENDLESS","BLITZ"]; // 0x002a6d4c..0x002a6da8

    // Native 0x00031000. CenterControl indices correspond to IDs 0..5 from
    // constructor 0x00031794. Actual native image/button sizes belong to host.
    public static void Layout(int width,int height,int direction,NativeMainMenuLayoutCalls calls)
    {
        calls.SetVisible(true);calls.Resize(width,height);calls.SetLogoLayout(direction);calls.SetContentBadge(false);
        if(direction==1)
        {
            calls.MoveLogo(90,13);
            calls.CenterControl(0,122,128);calls.CenterControl(1,122,210);
            calls.CenterControl(2,358,128);calls.CenterControl(3,358,210);
            calls.CenterControl(4,40,283);calls.CenterControl(5,442,283);
        }
        else
        {
            calls.MoveLogo(10,13);
            calls.CenterControl(0,160,133);calls.CenterControl(1,160,217);
            calls.CenterControl(2,160,301);calls.CenterControl(3,160,385);
            calls.CenterControl(4,37,447);calls.CenterControl(5,287,447);
        }
        calls.SetContentBadge(calls.TutorialNeeded(9));
    }

    // Native 0x0003117c. Preserve original timing/order including the two
    // different portrait/landscape timings for PopCap/options.
    public static void Enter(int direction,NativeMainMenuTransitionCalls calls)
    {
        calls.SlideLogo(2,0,.5f);
        if(direction==1)
        {
            calls.SlideControl(0,1,.075f,.575f);calls.SlideControl(1,1,.125f,.625f);
            calls.SlideControl(2,0,.075f,.575f);calls.SlideControl(3,0,.125f,.625f);
            calls.SlideControl(4,1,.2f,.7f);calls.SlideControl(5,0,.2f,.7f);
        }
        else
        {
            calls.SlideControl(0,3,0,.5f);calls.SlideControl(1,3,.075f,.575f);
            calls.SlideControl(2,3,.125f,.625f);calls.SlideControl(3,3,.2f,.7f);
            calls.SlideControl(4,1,.3f,.7f);calls.SlideControl(5,0,.3f,.7f);
        }
        calls.SetDuration(.9f);calls.PlayMusic("MUSICOFFSET_MAIN_MENU");
    }

    // Complete native 0x00030f70, with its no-op base entry omitted.
    public static void Exit(NativeMainMenuTransitionCalls calls)
    {
        calls.FadeLogo(0,.25f);
        for(int id=0;id<6;id++)calls.FadeControl(id,0,.25f);
        calls.SetDuration(.25f);
    }

    // Native ButtonDepress 0x00030e4c. OpenBlitz retains the separate app
    // 0x0003710c path rather than passing mode 9 into the ordinary-board ctor.
    public static void ButtonDepress(int id,NativeMainMenuActionCalls calls)
    {
        switch(id)
        {
            case 0:calls.SetMode(MobileGameMode.Classic);calls.OpenBoardOrResume();break;
            case 1:calls.SetMode(MobileGameMode.Action);calls.OpenBoardOrResume();break;
            case 2:calls.SetMode(MobileGameMode.Endless);calls.OpenBoardOrResume();break;
            case 3:calls.OpenBlitz();break;
            case 4:calls.MarkTutorialSeen(9);calls.SetAppState(26);break;
            case 5:calls.SetAppState(3);break;
        }
    }
}
