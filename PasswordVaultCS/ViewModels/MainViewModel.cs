using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.Versioning;
using System.Windows.Input;
using System.Windows.Threading;
using PasswordVault.Core;
using PasswordVault.Views;

namespace PasswordVault.ViewModels;

[SupportedOSPlatform("windows")]
internal sealed class MainViewModel : ViewModelBase, IDisposable
{
    private readonly Vault _vault;

    public ObservableCollection<EntryViewModel> Entries { get; } = [];

    private EntryViewModel? _selected;
    public EntryViewModel? Selected
    {
        get => _selected;
        set
        {
            Set(ref _selected, value);
            Notify(nameof(HasSelection));
            _passwordVisible = false;
            Notify(nameof(PasswordVisible));
            Notify(nameof(PasswordHidden));
            Notify(nameof(MaskedPassword));
            Notify(nameof(RevealButtonText));
        }
    }

    public bool HasSelection => _selected is not null;

    private string _search = string.Empty;
    public string Search
    {
        get => _search;
        set { Set(ref _search, value); ApplySearch(); }
    }

    private string _statusMessage = string.Empty;
    public string StatusMessage
    {
        get => _statusMessage;
        set => Set(ref _statusMessage, value);
    }

    private bool _passwordVisible;
    public bool PasswordVisible
    {
        get => _passwordVisible;
        private set
        {
            Set(ref _passwordVisible, value);
            Notify(nameof(PasswordHidden));
            Notify(nameof(MaskedPassword));
            Notify(nameof(RevealButtonText));
        }
    }
    public bool   PasswordHidden    => !_passwordVisible;
    public string MaskedPassword    => _passwordVisible ? (_selected?.GetPassword() ?? string.Empty) : "••••••••••••";
    public string RevealButtonText  => _passwordVisible ? "Hide" : "Show";

    public ICommand AddCommand         { get; }
    public ICommand EditCommand        { get; }
    public ICommand DeleteCommand      { get; }
    public ICommand CopyUsernameCommand { get; }
    public ICommand CopyPasswordCommand { get; }
    public ICommand TogglePasswordCommand { get; }
    public ICommand ClearSearchCommand { get; }

    internal MainViewModel(Vault vault)
    {
        _vault = vault;

        AddCommand            = new RelayCommand(AddEntry);
        EditCommand           = new RelayCommand(EditEntry,        () => HasSelection);
        DeleteCommand         = new RelayCommand(DeleteEntry,      () => HasSelection);
        CopyUsernameCommand   = new RelayCommand(CopyUsername,     () => HasSelection);
        CopyPasswordCommand   = new RelayCommand(CopyPassword,     () => HasSelection);
        TogglePasswordCommand = new RelayCommand(TogglePassword,   () => HasSelection);
        ClearSearchCommand    = new RelayCommand(() => Search = string.Empty);

        Reload();
    }

    private void Reload()
    {
        var prevId = Selected?.Id;
        Entries.Clear();
        foreach (var rec in _vault.Entries)
            Entries.Add(new EntryViewModel(rec));
        Selected = Entries.FirstOrDefault(e => e.Id == prevId);
        ApplySearch();
    }

    private void ApplySearch()
    {
        var term = _search.Trim();
        if (string.IsNullOrEmpty(term)) return;
        var match = Entries.FirstOrDefault(e =>
            e.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            e.Username.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            e.Url.Contains(term, StringComparison.OrdinalIgnoreCase));
        if (match is not null) Selected = match;
    }

    private void AddEntry()
    {
        var dlg = new EntryDialog { Owner = WpfApp.Current.MainWindow };
        if (dlg.ShowDialog() != true) return;
        var result = dlg.Result!;
        try
        {
            _vault.Add(new EntryRecord(0, result.Title, result.Username, result.Password, result.Url, result.Notes));
            Reload();
            Selected = Entries.FirstOrDefault(e => e.Title == result.Title);
            Flash($"Added \"{result.Title}\"");
        }
        catch (Exception ex) when (ex.Message.Contains("UNIQUE"))
        {
            WpfMsgBox.Show($"An entry titled \"{result.Title}\" already exists.", "Duplicate", WpfMsgBoxBtn.OK, WpfMsgBoxImg.Warning);
        }
    }

    private void EditEntry()
    {
        if (Selected is null) return;
        var dlg = new EntryDialog(Selected.Record) { Owner = WpfApp.Current.MainWindow };
        if (dlg.ShowDialog() != true) return;
        var result = dlg.Result!;
        try
        {
            var updated = result with { Id = Selected.Id };
            _vault.Update(updated);
            Reload();
            Selected = Entries.FirstOrDefault(e => e.Title == updated.Title);
            Flash($"Saved \"{updated.Title}\"");
        }
        catch (Exception ex) when (ex.Message.Contains("UNIQUE"))
        {
            WpfMsgBox.Show($"An entry titled \"{result.Title}\" already exists.", "Duplicate", WpfMsgBoxBtn.OK, WpfMsgBoxImg.Warning);
        }
    }

    private void DeleteEntry()
    {
        if (Selected is null) return;
        var r = WpfMsgBox.Show(
            $"Delete \"{Selected.Title}\"? This cannot be undone.",
            "Confirm Delete", WpfMsgBoxBtn.YesNo, WpfMsgBoxImg.Warning);
        if (r != WpfMsgBoxRes.Yes) return;
        var name = Selected.Title;
        _vault.Delete(Selected.Id);
        Reload();
        Flash($"Deleted \"{name}\"");
    }

    private void CopyUsername()
    {
        if (Selected is null) return;
        if (string.IsNullOrEmpty(Selected.Username)) { Flash("No username set."); return; }
        WpfClipboard.SetText(Selected.Username);
        Flash("Username copied to clipboard");
    }

    private void CopyPassword()
    {
        if (Selected is null) return;
        var pw = Selected.GetPassword();
        if (string.IsNullOrEmpty(pw)) { Flash("No password set."); return; }
        WpfClipboard.SetText(pw);
        Flash("Password copied to clipboard");
    }

    private void TogglePassword()
    {
        PasswordVisible = !_passwordVisible;
    }

    private DispatcherTimer? _flashTimer;
    private void Flash(string msg)
    {
        StatusMessage = msg;
        _flashTimer?.Stop();
        _flashTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _flashTimer.Tick += (_, _) => { StatusMessage = string.Empty; _flashTimer.Stop(); };
        _flashTimer.Start();
    }

    public void Dispose() => _vault.Dispose();
}
