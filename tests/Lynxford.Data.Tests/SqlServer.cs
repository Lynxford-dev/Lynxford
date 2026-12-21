using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace Lynxford.Data.Tests;

// One SQL Server in Docker for the whole test run, started by the first test that needs it; every test gets its own
// database on it. Never stopped here: Testcontainers removes the container when the test process ends.
internal static class SqlServer
{
    // A pinned tag: the same server every run, and no surprise download.
    private static readonly MsSqlContainer Container =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-CU18-ubuntu-22.04").Build();

    private static readonly SemaphoreSlim StartGate = new(1, 1);
    private static bool started;

    // A connection string to a database that does not exist yet; EnsureCreated makes it.
    public static async Task<string> NewDatabaseAsync()
    {
        await StartGate.WaitAsync();
        try
        {
            if (!started)
            {
                await Container.StartAsync();
                started = true;
            }
        }
        finally
        {
            StartGate.Release();
        }

        return new SqlConnectionStringBuilder(Container.GetConnectionString())
        {
            InitialCatalog = $"Test_{Guid.NewGuid():N}",
        }.ConnectionString;
    }
}
