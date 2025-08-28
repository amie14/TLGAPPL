using System;
using System.IO.Ports;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace TLGAPP.Services
{
    public class UssdService : BackgroundService
    {
        private readonly ILogger<UssdService> _logger;
        private readonly IServiceProvider _serviceProvider;
        private SerialPort? _serialPort;
        private const string ComPortName = "COM88"; // تأكد من أن هذا هو المنفذ الصحيح
        private const int BaudRate = 115200;
        private readonly StringBuilder _smsBuffer = new StringBuilder();

        public UssdService(ILogger<UssdService> logger, IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("UssdService is starting.");
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    InitializeSerialPort();
                    await ListenForDataAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "An error occurred in UssdService. Retrying in 10 seconds.");
                    _serialPort?.Dispose();
                    _serialPort = null;
                    await Task.Delay(10000, stoppingToken);
                }
            }
        }

        private void InitializeSerialPort()
        {
            if (_serialPort != null && _serialPort.IsOpen) return;
            _logger.LogInformation("Initializing serial port {ComPortName}...", ComPortName);
            _serialPort = new SerialPort(ComPortName, BaudRate)
            {
                Encoding = Encoding.GetEncoding("ISO-8859-1"),
                ReadTimeout = 500,
                WriteTimeout = 2000
            };
            _serialPort.Open();
            _logger.LogInformation("Serial port opened successfully.");
        }

        private async Task ListenForDataAsync(CancellationToken stoppingToken)
        {
            var buffer = new StringBuilder();
            while (!stoppingToken.IsCancellationRequested && _serialPort != null && _serialPort.IsOpen)
            {
                try
                {
                    var data = _serialPort.ReadExisting();
                    if (!string.IsNullOrEmpty(data))
                    {
                        buffer.Append(data);
                        string content = buffer.ToString();
                        int eolPos;

                        while ((eolPos = content.IndexOf('\n')) >= 0)
                        {
                            string line = content.Substring(0, eolPos).Trim();
                            content = content.Substring(eolPos + 1);

                            if (!string.IsNullOrWhiteSpace(line))
                            {
                                using (var scope = _serviceProvider.CreateScope())
                                {
                                    var sessionManager = scope.ServiceProvider.GetRequiredService<IUssdSessionManager>();

                                    if (line.StartsWith("USSD_RESULT:"))
                                    {
                                        sessionManager.HandleIncomingUssdMessage(line);
                                    }
                                    else if (line.StartsWith("SMS_RECEIVED:"))
                                    {
                                        var match = Regex.Match(line, @"TEXT=\[(.*?)\]");
                                        if (match.Success)
                                        {
                                            var hexText = match.Groups[1].Value;
                                            var decodedPart = DecodeUcs2HexToString(hexText);
                                            _smsBuffer.Append(decodedPart);
                                        }
                                    }
                                    else if (line == "SMS_END")
                                    {
                                        sessionManager.HandleFinalSmsResult(_smsBuffer.ToString());
                                        _smsBuffer.Clear();
                                    }
                                    else
                                    {
                                        _logger.LogInformation("Ignoring system message from modem: {Message}", line);
                                    }
                                }
                            }
                        }
                        buffer.Clear();
                        buffer.Append(content);
                    }
                }
                catch (TimeoutException) { /* تجاهل */ }

                await Task.Delay(100, stoppingToken);
            }
        }

        public Task SendUssdCommandAsync(string command, bool isReply)
        {
            if (_serialPort == null || !_serialPort.IsOpen)
            {
                throw new InvalidOperationException("Serial port is not open or configured.");
            }

            string formattedCommand = isReply ? $"REPLY_USSD:{command}" : $"NEW_USSD:{command}";

            _logger.LogInformation("Sending formatted command to modem: {Command}", formattedCommand);
            _serialPort.WriteLine(formattedCommand);
            return Task.CompletedTask;
        }


        private string DecodeUcs2HexToString(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return string.Empty;
            try
            {
                if (hex.StartsWith("FEFF")) hex = hex.Substring(4); // Remove BOM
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

        public override void Dispose()
        {
            _serialPort?.Dispose();
            base.Dispose();
        }
    }
}