namespace BaseFx.Events;

internal interface ISubscriber
{
    Task RunAsync(CancellationToken stoppingToken);
}