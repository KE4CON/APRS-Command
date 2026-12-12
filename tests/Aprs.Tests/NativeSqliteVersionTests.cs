using Microsoft.Data.Sqlite;
using Xunit;

namespace Aprs.Tests;

/// <summary>
/// KE4CON Engineering Standard (STACK-DOTNET.md, CVE-2025-6965): the native SQLite engine the program
/// actually loads must be 3.50.2 or newer. The version comes from the SQLitePCLRaw bundle, not from
/// Microsoft.Data.Sqlite, so a package change can quietly bring an older engine back — this test catches it.
/// </summary>
public sealed class NativeSqliteVersionTests
{
    [Fact]
    public void LoadedNativeSqlite_IsAtLeast3_50_2()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT sqlite_version()";
        var text = (string)command.ExecuteScalar()!;

        var version = Version.Parse(text);
        Assert.True(version >= new Version(3, 50, 2),
            $"Native SQLite {text} is older than 3.50.2 (CVE-2025-6965); update SQLitePCLRaw.");
    }
}
