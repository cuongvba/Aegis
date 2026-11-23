using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Aegis.Infrastructure.Services
{
    /// <summary>
    /// Background SLA 75%/100% &amp; 8-Cadence Workflow Scheduler Worker.
    /// Runs every 60 seconds without blocking startup.
    /// </summary>
    public class OmniWorkSlaHostedService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<OmniWorkSlaHostedService> _logger;

        public OmniWorkSlaHostedService(IServiceScopeFactory scopeFactory, ILogger<OmniWorkSlaHostedService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var svc = scope.ServiceProvider.GetRequiredService<OmniWorkService>();
                    var summary = await svc.RunSchedulerAndSlaSweepAsync(null, stoppingToken);
                    if (summary.GeneratedFromTemplates > 0 || summary.Warned75Count > 0 || summary.Escalated100Count > 0)
                    {
                        _logger.LogInformation(
                            "[OmniWorkSlaHostedService] Sweep | Generated={Generated}, Warn75={Warn75}, Escalated100={Esc100}",
                            summary.GeneratedFromTemplates, summary.Warned75Count, summary.Escalated100Count);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "[OmniWorkSlaHostedService] Sweep skipped due to transient error.");
                }

                await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
            }
        }
    }
}
