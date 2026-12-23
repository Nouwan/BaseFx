using NUnit.Framework;

namespace BaseFx.Events.Tests;

[SetUpFixture]
internal sealed class DatabaseFixture
{
    [OneTimeTearDown]
    public async Task StopAsync()
    {
        await SqlServerDatabase.StopServerAsync();
        await PostgresDatabase.StopServerAsync();
    }
}