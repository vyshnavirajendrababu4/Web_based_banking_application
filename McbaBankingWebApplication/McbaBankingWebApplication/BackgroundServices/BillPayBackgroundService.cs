using Microsoft.EntityFrameworkCore;

//BillPayBackgroundService
public class BillPayBackgroundService : BackgroundService
{
    private readonly ILogger<BillPayBackgroundService> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    public BillPayBackgroundService(ILogger<BillPayBackgroundService> logger, IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    //Override the ExecuteAsync from BackgroundService
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("BillPay background process started");
        try
        {
            //Process the due payments
            await ProcessDueBillPaymentsAsync(stoppingToken);
        }
        catch (Exception ex) { _logger.LogError(ex, "Startup BillPay error"); }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ProcessDueBillPaymentsAsync(stoppingToken); }
            catch (Exception ex) { _logger.LogError(ex, "BillPay error"); }

            try { await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken); }
            catch (TaskCanceledException) { }
        }
    }

    //Procedd the due bill payements
    private async Task ProcessDueBillPaymentsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<McbaBankingContext>();
        var tx = scope.ServiceProvider.GetRequiredService<TransferService>();

        var now = DateTime.UtcNow;

        var due = await db.BillPay
            .Where(b => b.Status != PaymentStatus.Paused && b.Status != PaymentStatus.Blocked &&
                        (b.Status == PaymentStatus.Pending || b.Status == PaymentStatus.Failed) &&
                        b.ScheduleTimeUtc <= now)
            .OrderBy(b => b.ScheduleTimeUtc)
            .Take(50)
            .ToListAsync(ct);

        foreach (var bill in due)
        {
            bill.Status = PaymentStatus.Processing;
            await db.SaveChangesAsync(ct);

            try
            {
                var (ok, err) = await tx.BillPayAsync(bill.AccountNumber, bill.Amount,
                    $"BillPay to Payee:{bill.PayeeID}");

                if (ok)
                {

                    if (bill.Period == BillPayPeriod.Monthly)
                    {
                        //Reschedule the next bill pay for the next month
                        bill.ScheduleTimeUtc = bill.ScheduleTimeUtc.AddMonths(1);
                        //Set the Payment status to pending to process the next payment
                        bill.Status = PaymentStatus.Pending;
                    }
                    else
                    {
                        //One off payments once done set the payment status to succeeded
                        bill.Status = PaymentStatus.Succeeded;
                    }
                }
                else
                {
                    bill.Status = PaymentStatus.Failed;
                    //Retry after 1hr for failed payments
                    bill.ScheduleTimeUtc = DateTime.UtcNow.AddHours(1);
                    _logger.LogWarning("BillPay {Id} failed: {Err}", bill.BillPayID, err);
                }
                //Save bill pay changes
                await db.SaveChangesAsync(ct);
            }
            catch (Exception ex)
            {
                bill.Status = PaymentStatus.Failed;
                bill.ScheduleTimeUtc = DateTime.UtcNow.AddHours(1);
                await db.SaveChangesAsync(ct);
                _logger.LogError(ex, "BillPay {Id} unexpected error", bill.BillPayID);
            }
        }
    }
}