using System;
using System.IO;
using System.Linq;
using AVFoundation;
using Foundation;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sexy;
using UIKit;

namespace Bejeweled2.iOS;

[Register("AppDelegate")]
internal sealed class AppDelegate : UIApplicationDelegate
{
    private static Sexy.Main game;
    private NSTimer insetTimer;
    private NSObject interruption;
    private static void Main(string[] args)=>UIApplication.Main(args,null,typeof(AppDelegate));
    public override void FinishedLaunching(UIApplication application)
    {
        string storage=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        Directory.CreateDirectory(storage);Constants.StorageDir=storage;
        ContentFS.Root=Path.Combine(AppContext.BaseDirectory,"Content");
        ImageFileLoader.PlatformDecoder=IosImageDecoder.Decode;
        EditManager.TextPromptHandler=(text,done)=>application.BeginInvokeOnMainThread(async()=>
        {
            try{done(await KeyboardInput.Show("Bejeweled 2","",text));}
            catch(Exception error){Console.Error.WriteLine("[keyboard] "+error.Message);done(null);}
        });
        Sexy.Main.NativeScreenSize=ScreenSize();
        Sexy.Main.AppFactory=host=>new Bejeweled2App(host);
        Sexy.Main.ExitHandler=()=>Environment.Exit(0);
        Sexy.Main.OpenUrlHandler=address=>application.BeginInvokeOnMainThread(()=>
        {
            using var url=NSUrl.FromString(address);
            if(url is not null)application.OpenUrl(url,new UIApplicationOpenUrlOptions(),null);
        });
        var audio=AVAudioSession.SharedInstance();
        audio.SetCategory(AVAudioSessionCategory.Playback,AVAudioSessionCategoryOptions.MixWithOthers,out var categoryError);
        if(categoryError is not null)Console.Error.WriteLine("[audio-session] "+categoryError.LocalizedDescription);
        audio.SetActive(true,out var activeError);
        if(activeError is not null)Console.Error.WriteLine("[audio-session] "+activeError.LocalizedDescription);
        interruption=AVAudioSession.Notifications.ObserveInterruption((_,eventArgs)=>
        {
            var music=GlobalStaticVars.gSexyAppBase?.mMusicInterface;
            if(music is null||music.isStopped)return;
            if(eventArgs.InterruptionType==AVAudioSessionInterruptionType.Began)music.PauseMusic();
            else if(application.ApplicationState==UIApplicationState.Active)
            {audio.SetActive(true,out var resumeError);if(resumeError is null)music.ResumeMusic();}
        });
        game=new Sexy.Main{applicationStoragePath=storage};game.Run();
        insetTimer=NSTimer.CreateRepeatingScheduledTimer(.2,_=>UpdateInsets());UpdateInsets();
    }
    private static Point ScreenSize()
    {
        var screen=UIScreen.MainScreen;double scale=(double)screen.Scale;
        return new((int)Math.Round((double)screen.Bounds.Width*scale),(int)Math.Round((double)screen.Bounds.Height*scale));
    }
    private static void UpdateInsets()
    {
        var window=UIApplication.SharedApplication.ConnectedScenes.OfType<UIWindowScene>()
            .SelectMany(scene=>scene.Windows).FirstOrDefault(w=>w.IsKeyWindow);
        if(window is null)return;
        var inset=window.SafeAreaInsets;double scale=(double)window.Screen.Scale;
        Sexy.Main.NativeScreenSize=new Point((int)Math.Round((double)window.Bounds.Width*scale),(int)Math.Round((double)window.Bounds.Height*scale));
        Sexy.Main.SafeInsetLeft=(int)Math.Ceiling((double)inset.Left*scale);Sexy.Main.SafeInsetTop=(int)Math.Ceiling((double)inset.Top*scale);
        Sexy.Main.SafeInsetRight=(int)Math.Ceiling((double)inset.Right*scale);Sexy.Main.SafeInsetBottom=(int)Math.Ceiling((double)inset.Bottom*scale);
    }
    public override void WillTerminate(UIApplication application)
    {
        insetTimer?.Invalidate();insetTimer?.Dispose();interruption?.Dispose();
        game?.Dispose();game=null;base.WillTerminate(application);
    }
}
