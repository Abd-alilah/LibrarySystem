using LibrarySystem.BLL.Interfaces;
using LibrarySystem.DAL.Models;
using LibrarySystem.DAL.UnitOfWork;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public class ReservationExpiryService : IHostedService, IDisposable
{
    private readonly ILogger<ReservationExpiryService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly int _expireAfterDays;
    private readonly TimeSpan _interval;
    private CancellationTokenSource? _cts;
    private Task? _executingTask;

    public ReservationExpiryService(IServiceProvider serviceProvider, IConfiguration config, ILogger<ReservationExpiryService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;

        int expireAfterDays = 3;
        int cleanupIntervalMinutes = 60;

        var expireAfterDaysStr = config.GetSection("Reservation:ExpireAfterDays")?.Value;
        if (!string.IsNullOrEmpty(expireAfterDaysStr) && int.TryParse(expireAfterDaysStr, out var parsedExpireAfterDays))
        {
            expireAfterDays = parsedExpireAfterDays;
        }
        _expireAfterDays = expireAfterDays;

        var cleanupIntervalMinutesStr = config.GetSection("Reservation:CleanupIntervalMinutes")?.Value;
        if (!string.IsNullOrEmpty(cleanupIntervalMinutesStr) && int.TryParse(cleanupIntervalMinutesStr, out var parsedCleanupIntervalMinutes))
        {
            cleanupIntervalMinutes = parsedCleanupIntervalMinutes;
        }
        _interval = TimeSpan.FromMinutes(cleanupIntervalMinutes);
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("ReservationExpiryService starting.");
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _executingTask = Task.Run(() => ExecuteAsync(_cts.Token));
        return Task.CompletedTask;
    }

    private async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var unit = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var email = scope.ServiceProvider.GetService<IEmailService>(); // optional

                var cutoff = DateTime.UtcNow.AddDays(-_expireAfterDays);
                var reservations = (await unit.Reservations.FindAsync(r => r.Status == "Active" && r.ReservationDate <= cutoff)).ToList();

                if (reservations.Any())
                {
                    _logger.LogInformation("Expiring {Count} reservations older than {Days} days", reservations.Count, _expireAfterDays);

                    foreach (var res in reservations)
                    {
                        res.Status = "Canceled";
                        unit.Reservations.Update(res);

                        // optionally notify the user
                        try
                        {
                            if (email != null)
                            {
                                var user = await unit.Users.GetByIdAsync(res.UserId);
                                if (user != null)
                                {
                                    await email.SendEmailAsync(user.Email, "Reservation expired",
                                        $"Your reservation for '{(res.Book?.Title ?? "a book")}' has expired.");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed sending expiry email for reservation {ReservationId}", res.Id);
                        }
                    }

                    await unit.CompleteAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error running ReservationExpiryService job");
            }

            await Task.Delay(_interval, token);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("ReservationExpiryService stopping.");
        _cts?.Cancel();
        return _executingTask ?? Task.CompletedTask;
    }

    public void Dispose() => _cts?.Dispose();
}
