using System;
using System.Security.Cryptography;
using System.Windows;
using PasswordVault.Core;

namespace PasswordVault.Views;

public partial class EntryDialog : Window
{
    internal EntryRecord? Result { get; private set; }

    internal EntryDialog(EntryRecord? prefill = null)
    {
        InitializeComponent();

        if (prefill is not null)
        {
            TbTitle.Text          = "Edit Entry";
            BtnSave.Content       = "Save Changes";
            TbEntryTitle.Text     = prefill.Title;
            TbUsername.Text       = prefill.Username;
            PbPassword.Password   = prefill.Password;
            TbUrl.Text            = prefill.Url;
            TbNotes.Text          = prefill.Notes;
        }

        TbEntryTitle.Focus();
    }

    private void Generate_Click(object sender, RoutedEventArgs e)
    {
        var length = (int)SliderLength.Value;
        PbPassword.Password = GeneratePassword(length);
    }

    private void SliderLength_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (TbLengthVal is not null)
            TbLengthVal.Text = ((int)e.NewValue).ToString();
    }

    private static string GeneratePassword(int length)
    {
        const string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!@#$%^&*()-_=+[]{}";
        var pw = new char[length];
        for (int i = 0; i < length; i++)
            pw[i] = chars[RandomNumberGenerator.GetInt32(chars.Length)];
        return new string(pw);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        TbError.Text = string.Empty;

        var title    = TbEntryTitle.Text.Trim();
        var username = TbUsername.Text.Trim();
        var password = PbPassword.Password;
        var url      = TbUrl.Text.Trim();
        var notes    = TbNotes.Text.Trim();

        if (string.IsNullOrWhiteSpace(title))
        { TbError.Text = "Title is required."; return; }

        if (string.IsNullOrWhiteSpace(password))
        { TbError.Text = "Password is required."; return; }

        Result = new EntryRecord(0, title, username, password, url, notes);
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
        => DialogResult = false;
}
