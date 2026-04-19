using System.Runtime.Versioning;
using System.Windows;
using PasswordVault.Core;
using PasswordVault.ViewModels;
using PasswordVault.Views;

namespace PasswordVault;

[SupportedOSPlatform("windows")]
public partial class App : System.Windows.Application
{
    private readonly Vault _vault = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var unlock = new UnlockWindow(_vault);
        if (unlock.ShowDialog() != true)
        {
            _vault.Dispose();
            Shutdown();
            return;
        }

        var vm   = new MainViewModel(_vault);
        var main = new MainWindow(vm);
        MainWindow   = main;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        main.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _vault.Dispose();
        base.OnExit(e);
    }
}
