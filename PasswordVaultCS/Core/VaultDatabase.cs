using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace PasswordVault.Core;

internal sealed class VaultDatabase : IDisposable
{
    private SqliteConnection _conn = null!;

    internal void Open(string path, byte[] aesKey)
    {
        Batteries_V2.Init();

        var hex     = Convert.ToHexString(aesKey);
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode       = SqliteOpenMode.ReadWriteCreate
        };
        _conn = new SqliteConnection(builder.ToString());
        _conn.Open();

        using var pragma = _conn.CreateCommand();
        pragma.CommandText = $"PRAGMA key = \"x'{hex}'\";";
        pragma.ExecuteNonQuery();

        using var journal = _conn.CreateCommand();
        journal.CommandText = "PRAGMA journal_mode=WAL;";
        journal.ExecuteNonQuery();

        Migrate();
    }

    private void Migrate()
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS entries (
                id       INTEGER PRIMARY KEY AUTOINCREMENT,
                title    TEXT    NOT NULL COLLATE NOCASE,
                username TEXT    NOT NULL DEFAULT '',
                password TEXT    NOT NULL DEFAULT '',
                url      TEXT    NOT NULL DEFAULT '',
                notes    TEXT    NOT NULL DEFAULT '',
                created  INTEGER NOT NULL DEFAULT (unixepoch()),
                updated  INTEGER NOT NULL DEFAULT (unixepoch())
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ux_entries_title ON entries(title);
            """;
        cmd.ExecuteNonQuery();
    }

    internal IReadOnlyList<EntryRecord> LoadAll()
    {
        var list = new List<EntryRecord>();
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "SELECT id, title, username, password, url, notes FROM entries ORDER BY title;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2),
                         r.GetString(3), r.GetString(4), r.GetString(5)));
        return list;
    }

    internal void Insert(EntryRecord rec)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO entries(title, username, password, url, notes)
            VALUES($t,$u,$p,$r,$n);
            """;
        cmd.Parameters.AddWithValue("$t", rec.Title);
        cmd.Parameters.AddWithValue("$u", rec.Username);
        cmd.Parameters.AddWithValue("$p", rec.Password);
        cmd.Parameters.AddWithValue("$r", rec.Url);
        cmd.Parameters.AddWithValue("$n", rec.Notes);
        cmd.ExecuteNonQuery();
    }

    internal void Update(EntryRecord rec)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = """
            UPDATE entries
            SET title=$t, username=$u, password=$p, url=$r, notes=$n,
                updated=unixepoch()
            WHERE id=$id;
            """;
        cmd.Parameters.AddWithValue("$t",  rec.Title);
        cmd.Parameters.AddWithValue("$u",  rec.Username);
        cmd.Parameters.AddWithValue("$p",  rec.Password);
        cmd.Parameters.AddWithValue("$r",  rec.Url);
        cmd.Parameters.AddWithValue("$n",  rec.Notes);
        cmd.Parameters.AddWithValue("$id", rec.Id);
        cmd.ExecuteNonQuery();
    }

    internal void Delete(long id)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "DELETE FROM entries WHERE id=$id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void Dispose() => _conn?.Dispose();
}

internal sealed record EntryRecord(
    long   Id,
    string Title,
    string Username,
    string Password,
    string Url,
    string Notes);
