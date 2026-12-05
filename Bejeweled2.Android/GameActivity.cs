using System;
using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Microsoft.Xna.Framework;
using Sexy;

namespace Bejeweled2.Android
{
    [Activity(Label = "Bejeweled 2", MainLauncher = true, Exported = true,
        ScreenOrientation = ScreenOrientation.FullUser,
        ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize |
            ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.ScreenLayout | ConfigChanges.UiMode)]
    public sealed class GameActivity : AndroidGameActivity
    {
        private Sexy.Main game;
        private AndroidNativeTextEntry textEntry;
        private bool contentViewReady;
        protected override void OnCreate(Bundle bundle)
        {
            base.OnCreate(bundle);
            Window.AddFlags(WindowManagerFlags.Fullscreen | WindowManagerFlags.KeepScreenOn);
            ConfigureFullscreen();
            ContentFS.Root = ApkContentSource.AssetRoot;
            ContentFS.Source = new ApkContentSource(this);
            ImageFileLoader.PlatformDecoder=AndroidImageDecoder.Decode;
            string storage = FilesDir.AbsolutePath;
            Constants.StorageDir = storage;
            var size = Resources.DisplayMetrics;
            Sexy.Main.NativeScreenSize = new Point(size.WidthPixels, size.HeightPixels);
            bool inspect = Intent.GetBooleanExtra("inspect-resources", false);
            Sexy.Main.AppFactory = host => new Bejeweled2App(host, inspect);
            Sexy.Main.ExitHandler = () => RunOnUiThread(FinishAndRemoveTask);
            Sexy.Main.OpenUrlHandler = url => RunOnUiThread(() =>
            {
                try { StartActivity(new global::Android.Content.Intent(global::Android.Content.Intent.ActionView,
                    global::Android.Net.Uri.Parse(url))); }
                catch(global::Android.Content.ActivityNotFoundException ex) { Console.Error.WriteLine($"[browser] {ex.Message}"); }
            });
            game = new Sexy.Main { applicationStoragePath = storage };
            var container=new global::Android.Widget.FrameLayout(this);
            var gameView=(View)game.Services.GetService(typeof(View));
            gameView.LayoutChange+=(_,e)=>
            {
                int width=e.Right-e.Left,height=e.Bottom-e.Top;
                if(width>0&&height>0)Sexy.Main.NativeScreenSize=new Point(width,height);
            };
            container.AddView(gameView,new global::Android.Widget.FrameLayout.LayoutParams(-1,-1));
            textEntry=new AndroidNativeTextEntry(this,container);
            Window.SetSoftInputMode(SoftInput.AdjustNothing);
            SetContentView(container);
            contentViewReady=true;
            HideSystemBars();
            container.SetOnApplyWindowInsetsListener(new InsetsListener(UpdateSafeInsets));
            container.RequestApplyInsets();
            game.Run();
        }

        // Host presentation, following Peggle/Bookworm's immersive lifecycle.
#pragma warning disable CA1422
        private void ConfigureFullscreen()
        {
            if(OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                Window.SetDecorFitsSystemWindows(false);
                Window.Attributes.LayoutInDisplayCutoutMode=LayoutInDisplayCutoutMode.Always;
            }
            else if(OperatingSystem.IsAndroidVersionAtLeast(28))
                Window.Attributes.LayoutInDisplayCutoutMode=LayoutInDisplayCutoutMode.ShortEdges;
            Window.Attributes=Window.Attributes;
            Window.SetStatusBarColor(global::Android.Graphics.Color.Transparent);
            Window.SetNavigationBarColor(global::Android.Graphics.Color.Transparent);
            if(OperatingSystem.IsAndroidVersionAtLeast(29))
            {Window.StatusBarContrastEnforced=false;Window.NavigationBarContrastEnforced=false;}
        }
        private void HideSystemBars()
        {
            // PhoneWindow.GetInsetsController dereferences its DecorView. It
            // must not run during early OnCreate before SetContentView.
            if(!contentViewReady)return;
            if(OperatingSystem.IsAndroidVersionAtLeast(30)&&Window.InsetsController is {} controller)
            {
                controller.Hide(WindowInsets.Type.SystemBars());
                controller.SystemBarsBehavior=(int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe;
                controller.SetSystemBarsAppearance(0,(int)(WindowInsetsControllerAppearance.LightStatusBars|WindowInsetsControllerAppearance.LightNavigationBars));
            }
            else Window.DecorView.SystemUiFlags=SystemUiFlags.LayoutStable|SystemUiFlags.LayoutFullscreen|
                SystemUiFlags.LayoutHideNavigation|SystemUiFlags.Fullscreen|SystemUiFlags.HideNavigation|SystemUiFlags.ImmersiveSticky;
        }
        private static void UpdateSafeInsets(WindowInsets insets)
        {
            int left=0,top=0,right=0,bottom=0;
            if(OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                // Cutout insets already follow the current window rotation.
                // Mandatory gestures also report the hidden navigation area,
                // which must not create an empty opposite edge in fullscreen.
                var safe=insets.GetInsets(WindowInsets.Type.DisplayCutout());
                left=safe.Left;top=safe.Top;right=safe.Right;bottom=safe.Bottom;
            }
            else
            {
                if(OperatingSystem.IsAndroidVersionAtLeast(28)&&insets.DisplayCutout is {} cutout)
                {left=cutout.SafeInsetLeft;top=cutout.SafeInsetTop;right=cutout.SafeInsetRight;bottom=cutout.SafeInsetBottom;}
            }
            Sexy.Main.SafeInsetLeft=left;Sexy.Main.SafeInsetTop=top;Sexy.Main.SafeInsetRight=right;Sexy.Main.SafeInsetBottom=bottom;
        }
        private sealed class InsetsListener(Action<WindowInsets> update):Java.Lang.Object,View.IOnApplyWindowInsetsListener
        {public WindowInsets OnApplyWindowInsets(View view,WindowInsets insets){update(insets);return insets;}}
        public override void OnWindowFocusChanged(bool hasFocus)
        {base.OnWindowFocusChanged(hasFocus);if(hasFocus){HideSystemBars();Window.DecorView.RequestApplyInsets();}}
        public override void OnConfigurationChanged(global::Android.Content.Res.Configuration configuration)
        {base.OnConfigurationChanged(configuration);Window.DecorView.Post(()=>Window.DecorView.RequestApplyInsets());}
#pragma warning restore CA1422

        protected override void OnDestroy(){Sexy.Main.OpenUrlHandler=null;textEntry?.Dispose();Sexy.Main.SafeInsetLeft=Sexy.Main.SafeInsetTop=Sexy.Main.SafeInsetRight=Sexy.Main.SafeInsetBottom=0;base.OnDestroy();}

#pragma warning disable CA1422, CS0672
        public override void OnBackPressed() => Sexy.Main.BackRequested = true;
#pragma warning restore CA1422, CS0672
    }
}
