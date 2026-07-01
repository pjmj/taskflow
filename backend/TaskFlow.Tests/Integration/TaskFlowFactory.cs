using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace TaskFlow.Tests.Integration;

/// <summary>
/// Boots the real API in-process for integration tests, backed by a shared in-memory SQLite
/// database. A single keep-alive connection is held open for the factory's lifetime so the
/// in-memory database (and the data the app seeds into it on startup) survives between requests.
/// </summary>
public class TaskFlowFactory : WebApplicationFactory<Program>
{
    // Named shared-cache in-memory database so every connection sees the same data.
    private const string ConnString = "DataSource=file:taskflow-int-tests;Mode=Memory;Cache=Shared";
    private readonly SqliteConnection _keepAlive;

    public TaskFlowFactory()
    {
        _keepAlive = new SqliteConnection(ConnString);
        _keepAlive.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            // Only the database connection is overridden here. JWT settings are intentionally left
            // to appsettings.json: the API reads the signing key for token *validation* at builder
            // time (before these overrides apply), while the token *service* reads it later via
            // IOptions — overriding only one side would desync the keys and reject every token.
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Provider"] = "Sqlite",
                ["ConnectionStrings:Sqlite"] = ConnString
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _keepAlive.Dispose();
        base.Dispose(disposing);
    }
}
