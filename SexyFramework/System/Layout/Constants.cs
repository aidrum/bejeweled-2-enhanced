using Microsoft.Xna.Framework;

namespace Sexy
{
    // Host adaptation: this iPhone build has one 320x480 logical resource set.
    // Pixel scaling belongs to ScreenScales; do not import Bookworm's iPad layouts.
    public static class Constants
    {
        public enum LanguageIndex { en, fr, de, es, it, sv, pt }
        public static bool Loaded = true;
        public static Point BackBufferSize = new Point(320, 480);
        public static bool Landscape;
        public static int ScreenWidth => Landscape ? BackBufferSize.Y : BackBufferSize.X;
        public static int ScreenHeight => Landscape ? BackBufferSize.X : BackBufferSize.Y;
        public static int DefaultWindowWidth = 640;
        public static int DefaultWindowHeight = 960;
        public static float S = 1f;
        public static string StorageDir;
        public static int TextureSide = 320;
        public static DisplayOrientation SupportedOrientations = DisplayOrientation.Portrait | DisplayOrientation.PortraitDown |
            DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;
        private static LanguageIndex mLanguage = LanguageIndex.en;
        public static LanguageIndex Language
        {
            get => mLanguage;
            set { mLanguage = value; ContentFS.Language = value.ToString(); }
        }
        public static void ChooseLayout(int width, int height) { BackBufferSize = new Point(320, 480); }
        public static Point? RelayoutFor(int width, int height) => null;
        public static void ChooseDesktopLayout(int width, int height)
        {
            ChooseLayout(width, height);
            DefaultWindowHeight = System.Math.Min(960, System.Math.Max(480, height * 85 / 100));
            DefaultWindowWidth = DefaultWindowHeight * 2 / 3;
        }
        public static float InvertAndScale(float value) => value * S;
    }
}
