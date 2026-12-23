using Microsoft.EntityFrameworkCore;

namespace BaseFx.Events.Tests;

internal interface IDatabase : IAsyncDisposable
{
    Task StartAsync();
    void Configure(DbContextOptionsBuilder options);
}