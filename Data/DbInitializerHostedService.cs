using Microsoft.EntityFrameworkCore;

namespace Matright.Api.Data;

public sealed class DbInitializerHostedService(IServiceProvider services)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await DbInitializer.InitializeAsync(services);
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
