using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using TLGAPP.Models;
using TLGAPP.Data;

namespace TLGAPP.Services
{
    public class FlexyService : IFlexyService
    {
        private readonly ISettingsService _settingsService;
        private readonly IUssdSessionManager _sessionManager;
        private readonly ILogger<FlexyService> _logger;
        private readonly SemaphoreSlim _modemSemaphore;
        private readonly ApplicationDbContext _context;

        public FlexyService(
            ISettingsService settingsService,
            IUssdSessionManager sessionManager,
            ILogger<FlexyService> logger,
            SemaphoreSlim modemSemaphore,
            ApplicationDbContext context)
        {
            _settingsService = settingsService;
            _sessionManager = sessionManager;
            _logger = logger;
            _modemSemaphore = modemSemaphore;
            _context = context;
        }

        public async Task<FlexyResult> SendFlexyAsync(string phoneNumber, int amount, int userId)
        {
            _logger.LogInformation("Flexy request received for user {UserId}. Waiting for modem slot...", userId);
            await _modemSemaphore.WaitAsync();
            _logger.LogInformation("Modem slot acquired for user {UserId}. Proceeding with Flexy.", userId);

            var transaction = new Transaction
            {
                UserId = userId,
                TargetPhoneNumber = phoneNumber,
                Amount = amount,
                Timestamp = DateTime.UtcNow,
                Status = "Processing",
                Result = "Awaiting USSD dialog response...",
                UssdCommand = "To be built..."
            };

            try
            {
                _context.Transactions.Add(transaction);
                await _context.SaveChangesAsync();
                _logger.LogInformation("Initial transaction record {TransactionId} saved with status 'Processing'.", transaction.TransactionId);

                var settings = await _settingsService.GetAllSettingsAsync();
                var prefix = settings.GetValueOrDefault("UssdPrefix", "630");
                var serviceCode = settings.GetValueOrDefault("UssdServiceCode", "04");
                var pin = settings.GetValueOrDefault("UssdPin", "00000");

                string command = $"*{prefix}*{phoneNumber}*{serviceCode}*{amount}*{pin}#";
                transaction.UssdCommand = command;
                _context.Transactions.Update(transaction);
                await _context.SaveChangesAsync();

                // استدعاء الجلسة القصيرة التي تنتظر فقط حوار الـ USSD
                string ussdDialogResult = await _sessionManager.StartShortSessionAsync(transaction);

                // تحديث السجل بنتيجة الحوار الأولي
                transaction.Result = ussdDialogResult;
                _context.Transactions.Update(transaction);
                await _context.SaveChangesAsync();

                // إرجاع استجابة نجاح مبدئي فورًا
                return new FlexyResult(true, "Your request has been sent successfully and is being processed. You will be notified of the final outcome.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred during the USSD dialog for transaction {TransactionId}", transaction.TransactionId);

                if (transaction.TransactionId > 0)
                {
                    transaction.Status = "Failed";
                    transaction.Result = $"USSD Dialog Error: {ex.Message}";
                    _context.Transactions.Update(transaction);
                    await _context.SaveChangesAsync();
                }

                return new FlexyResult(false, "An error occurred while initiating the Flexy request.");
            }
            finally
            {
                // تحرير المودم فورًا بعد انتهاء الحوار للسماح للطلب التالي بالمرور
                _modemSemaphore.Release();
                _logger.LogInformation("Modem slot released after USSD dialog for user {UserId}.", userId);
            }
        }
    }
}