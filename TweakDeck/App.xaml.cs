using System.Windows;
using TweakDeck.Services;

namespace TweakDeck;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Length == 2 && e.Args[0] == "--apply-update")
        {
            Shutdown(UpdateProcess.Run(e.Args[1]));
            return;
        }

        bool updateFailed = e.Args.Length == 2 && e.Args[0] == "--update-failed";
        if (e.Args.Length == 2 && (updateFailed || e.Args[0] == "--update-complete"))
            _ = UpdateProcess.CleanAfterRelaunchAsync(e.Args[1]);

        new MainWindow(updateFailed).Show();
    }
}
