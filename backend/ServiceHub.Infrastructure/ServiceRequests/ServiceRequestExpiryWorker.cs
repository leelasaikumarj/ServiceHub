using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ServiceHub.Application.ServiceRequests;

namespace ServiceHub.Infrastructure.ServiceRequests;

/// <summary>Periodically processes persisted service-request expiry timestamps.</summary>
public sealed class ServiceRequestExpiryWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<ServiceRequestExpiryWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromMinutes(1);

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        using var timer = new PeriodicTimer(PollingInterval, timeProvider);

        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var processor = scope.ServiceProvider.GetRequiredService<IServiceRequestExpiryProcessor>();
                var closedCount = await processor.CloseExpiredAsync(timeProvider.GetUtcNow(), stoppingToken);
                if (closedCount > 0)
                    logger.LogInformation("Closed {Count} expired service requests.", closedCount);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (SqlException exception)
            {
                logger.LogError(exception, "Service-request expiry processing failed because the database was unavailable.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
