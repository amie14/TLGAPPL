using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TLGAPP.Data;
using TLGAPP.Models;

namespace TLGAPP.Services
{
    public class UssdSessionManager : IUssdSessionManager
    {
        private readonly ILogger<UssdSessionManager> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly ConcurrentDictionary<string, UssdSession> _activeSessions = new();

        public UssdSessionManager(ILogger<UssdSessionManager> logger, IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        public async Task<string> StartShortSessionAsync(Transaction transaction)
        {
            if (FindActiveSession() != null)
            {
                throw new InvalidOperationException("Another USSD session is already in progress.");
            }

            var session = new UssdSession(transaction);
            _activeSessions[session.SessionId] = session;
            _logger.LogInformation("Starting new SHORT USSD session {SessionId} for transaction {TransactionId}", session.SessionId, transaction.TransactionId);

            try
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var ussdService = scope.ServiceProvider.GetRequiredService<UssdService>();
                    await ussdService.SendUssdCommandAsync(transaction.UssdCommand, isReply: false);
                }
                return await session.WaitForCompletion();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting USSD session {SessionId}", session.SessionId);
                session.Fail(ex.Message);
                _activeSessions.TryRemove(session.SessionId, out _);
                throw;
            }
        }

        public void HandleIncomingUssdMessage(string rawMessage)
        {
            var activeSession = FindActiveSession();
            if (activeSession == null)
            {
                _logger.LogWarning("Received a USSD message but no active session was found. Message: {Message}", rawMessage);
                return;
            }

            var match = Regex.Match(rawMessage, @"TEXT=\[(.*?)\]");
            if (!match.Success) return;

            var hexContent = match.Groups[1].Value;
            var decodedMessage = DecodeUcs2HexToString(hexContent);

            _logger.LogInformation("Handling incoming message for session {SessionId}: {Message}", activeSession.SessionId, decodedMessage);

            if (IsConfirmationMessage(decodedMessage))
            {
                activeSession.State = UssdSessionState.WaitingForConfirmation;
                _logger.LogInformation("Session {SessionId} is waiting for confirmation. Sending '1' automatically.", activeSession.SessionId);
                SendConfirmationReply();
            }
            else
            {
                _logger.LogInformation("Short session {SessionId} completed with final dialog message.", activeSession.SessionId);
                activeSession.Complete(decodedMessage);
                _activeSessions.TryRemove(activeSession.SessionId, out _);
            }
        }

        // --- بداية الدالة المعدلة بالكامل ---
        public void HandleFinalSmsResult(string finalSmsText)
        {
            _logger.LogInformation("Received final SMS result for background verification. Full Text: '{SmsText}'", finalSmsText);

            using (var scope = _serviceProvider.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                Transaction? transactionToUpdate = null;

                // محاولة الربط الذكي أولاً
                var phoneNumberMatch = Regex.Match(finalSmsText, @"vers le (\d{10})");
                var amountMatch = Regex.Match(finalSmsText, @"montant de ([\d\.]+)");

                if (phoneNumberMatch.Success && amountMatch.Success)
                {
                    var phoneNumber = phoneNumberMatch.Groups[1].Value;
                    var amountString = amountMatch.Groups[1].Value.Split('.')[0];
                    if (int.TryParse(amountString, out int amount))
                    {
                        transactionToUpdate = dbContext.Transactions
                            .Include(t => t.User)
                            .Where(t => t.Status == "Processing" &&
                                        t.TargetPhoneNumber == phoneNumber &&
                                        t.Amount == amount)
                            .OrderBy(t => t.Timestamp)
                            .FirstOrDefault();
                    }
                }

                // إذا فشل الربط الذكي، ابحث عن أقدم معاملة قيد الانتظار كحل بديل
                if (transactionToUpdate == null)
                {
                    _logger.LogWarning("Smart-linking failed. Falling back to oldest 'Processing' transaction.");
                    transactionToUpdate = dbContext.Transactions
                        .Include(t => t.User)
                        .Where(t => t.Status == "Processing")
                        .OrderBy(t => t.Timestamp)
                        .FirstOrDefault();
                }

                if (transactionToUpdate == null)
                {
                    _logger.LogError("FATAL: Received an SMS but could not find any transaction to update.");
                    return;
                }

                // تحديد حالة النجاح بناءً على كلمات مفتاحية أكثر عمومية
                bool isSuccess = finalSmsText.ToLower().Contains("recharger") ||
                                 finalSmsText.ToLower().Contains("transaction") ||
                                 finalSmsText.ToLower().Contains("successful");

                transactionToUpdate.Status = isSuccess ? "Success" : "Failed";
                transactionToUpdate.Result = finalSmsText;

                dbContext.SaveChanges();
                _logger.LogInformation("Transaction {TransactionId} updated to final status: {Status}", transactionToUpdate.TransactionId, transactionToUpdate.Status);

                // منطق إرسال الإشعار (يبقى كما هو)
                var settingsService = scope.ServiceProvider.GetRequiredService<ISettingsService>();
                var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

                var notifyOnSuccess = bool.Parse(settingsService.GetSettingAsync("NotifyOnSuccess").GetAwaiter().GetResult() ?? "false");
                var notifyOnFailure = bool.Parse(settingsService.GetSettingAsync("NotifyOnFailure").GetAwaiter().GetResult() ?? "true");

                if ((isSuccess && notifyOnSuccess) || (!isSuccess && notifyOnFailure))
                {
                    if (transactionToUpdate.User != null && !string.IsNullOrEmpty(transactionToUpdate.User.FcmToken))
                    {
                        string title = isSuccess ? "Flexy Success" : "Flexy Failed";
                        string body = isSuccess ? $"Your recharge of {transactionToUpdate.Amount} DZD to {transactionToUpdate.TargetPhoneNumber} was successful."
                                                : $"Your recharge to {transactionToUpdate.TargetPhoneNumber} failed.";

                        notificationService.SendNotificationAsync(transactionToUpdate.User.FcmToken, title, body).GetAwaiter();
                    }
                }
            }
        }
        // --- نهاية الدالة المعدلة بالكامل ---

        private bool IsConfirmationMessage(string message)
        {
            return (message.Contains("1") && (message.ToLower().Contains("ok") || message.ToLower().Contains("confirmer")));
        }

        private void SendConfirmationReply()
        {
            Task.Run(async () => {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var ussdService = scope.ServiceProvider.GetRequiredService<UssdService>();
                    await ussdService.SendUssdCommandAsync("1", isReply: true);
                }
            });
        }

        private string DecodeUcs2HexToString(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return string.Empty;
            try
            {
                if (hex.StartsWith("FEFF", StringComparison.OrdinalIgnoreCase)) hex = hex.Substring(4);
                var bytes = new byte[hex.Length / 2];
                for (int i = 0; i < bytes.Length; i++)
                {
                    bytes[i] = byte.Parse(hex.Substring(i * 2, 2), NumberStyles.HexNumber);
                }
                return Encoding.BigEndianUnicode.GetString(bytes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to decode UCS2 hex string: {Hex}", hex);
                return "[Decode Error]";
            }
        }

        public UssdSession? FindActiveSession()
        {
            return _activeSessions.Values.FirstOrDefault(s => s.State == UssdSessionState.Started || s.State == UssdSessionState.WaitingForConfirmation);
        }
    }
}