using Sexy;

namespace Bejeweled2.Desktop;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        string storage = Environment.GetEnvironmentVariable("SEXY_STORAGE_DIR") ??
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Bejeweled2Enhanced");
        Directory.CreateDirectory(storage);
        Constants.StorageDir = storage;
        bool probe = args.Contains("--inspect-resources");
        Sexy.Main.AppFactory = host => new Bejeweled2App(host, probe);
        using var game = new Sexy.Main { applicationStoragePath = storage, AutoOrientDesktop = true };
        game.Window.Title = "Bejeweled 2";
        game.Run();
    }
}
