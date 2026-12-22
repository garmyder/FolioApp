// src/Infrastructure/Services/LibraryFileInspector.cs

using System.IO;
using Microsoft.Data.Sqlite;

namespace Folio.Infrastructure.Services;

/// <summary>
/// Performs a lightweight read-only check to decide whether a SQLite file
/// looks like a Folio library before registering it during discovery.
/// </summary>
internal sealed class LibraryFileInspector {
    /// <summary>
    /// Returns <c>true</c> if <paramref name="dbFilePath"/> can be opened as SQLite
    /// and contains the expected Folio schema tables.
    /// </summary>
    public bool IsFolioLibrary(string dbFilePath) {
        if (!File.Exists(dbFilePath))
            return false;

        var builder = new SqliteConnectionStringBuilder {
            DataSource = dbFilePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false // Release the file handle right after the check
        };

        try {
            using var connection = new SqliteConnection(builder.ConnectionString);
            connection.Open();

            return HasRequiredTables(connection, "__EFMigrationsHistory", "Books");
        } catch (SqliteException) {
            return false;
        }
    }

    private static bool HasRequiredTables(SqliteConnection connection, params string[] tables) {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table';";

        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            existing.Add(reader.GetString(0));

        foreach (var table in tables) {
            if (!existing.Contains(table))
                return false;
        }

        return true;
    }
}
