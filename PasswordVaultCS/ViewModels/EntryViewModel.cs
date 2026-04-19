using PasswordVault.Core;

namespace PasswordVault.ViewModels;

internal sealed class EntryViewModel(EntryRecord rec) : ViewModelBase
{
    internal EntryRecord Record { get; private set; } = rec;

    public long   Id       => Record.Id;
    public string Title    => Record.Title;
    public string Username => Record.Username;
    public string Url      => Record.Url;
    public string Notes    => Record.Notes;

    // Password is intentionally not exposed as a property to avoid
    // accidental binding that would keep plaintext in memory longer.
    internal string GetPassword() => Record.Password;

    internal void UpdateRecord(EntryRecord updated)
    {
        Record = updated;
        Notify(nameof(Title));
        Notify(nameof(Username));
        Notify(nameof(Url));
        Notify(nameof(Notes));
    }
}
