namespace PaymentService.Services.Recurring
{
    public class RecurringRunnerHostedService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<RecurringRunnerHostedService> _logger;

        public RecurringRunnerHostedService(IServiceProvider serviceProvider, ILogger<RecurringRunnerHostedService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var service = scope.ServiceProvider.GetRequiredService<IRecurringTransactionService>();
                    var generated = await service.RunDueAsync(DateTime.Now);
                    if (generated > 0)
                        _logger.LogInformation("Generated {Count} recurring transactions", generated);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Recurring transaction runner failed");
                }

                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }
    }
}
