using System.Runtime.Versioning;
using System.Threading.Tasks;
using System.Windows;
using PasswordVault.Core;
using PasswordVault.ViewModels;
using WinKey     = System.Windows.Input.Key;
using WinKeyArgs = System.Windows.Input.KeyEventArgs;

namespace PasswordVault.Views;

[SupportedOSPlatform("windows")]
public partial class UnlockWindow : Window
{
    private readonly Vault           _vault;
    private readonly UnlockViewModel _vm;

    internal UnlockWindow(Vault vault)
    {
        _vault = vault;
        _vm    = new UnlockViewModel
        {
            IsNewVault = !vault.VaultExists(),
            HasHello   = !vault.VaultExists() ? false : vault.HelloKeyExists()
        };
        InitializeComponent();
        DataContext    = _vm;
        BtnUnlock.Content = _vm.IsNewVault ? "Create Vault & Continue" : "Unlock";
        PbPassword.Focus();
    }

    [SupportedOSPlatform("windows10.0.17763.0")]
    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (_vm.HasHello)
        {
            await Task.Delay(150);
            await TryWindowsHelloAsync();
        }
    }

    [SupportedOSPlatform("windows10.0.17763.0")]
    private void Hello_Click(object sender, RoutedEventArgs e)
        => _ = TryWindowsHelloAsync();

    [SupportedOSPlatform("windows10.0.17763.0")]
    private async Task TryWindowsHelloAsync()
    {
        if (BtnHello is not null) BtnHello.IsEnabled = false;
        var result = await _vault.TryUnlockWithHelloAsync();
        if (BtnHello is not null) BtnHello.IsEnabled = true;

        if (result == HelloUnlockResult.Success)
        {
            DialogResult = true;
            return;
        }

        if (result == HelloUnlockResult.NotAvailable)
            _vm.HasHello = false;

        PbPassword.Focus();
    }

    private void Unlock_Click(object sender, RoutedEventArgs e) => TryUnlock();

    private void Password_KeyDown(object sender, WinKeyArgs e)
    {
        if (e.Key == WinKey.Enter) TryUnlock();
    }

    private void TryUnlock()
    {
        _vm.Password        = PbPassword.Password;
        _vm.ConfirmPassword = PbConfirm.Password;

        if (!_vm.TryUnlock(_vault, out var err))
        {
            _vm.ErrorMessage = err;
            PbPassword.Clear();
            PbConfirm.Clear();
            PbPassword.Focus();
            return;
        }

        DialogResult = true;
    }
}
