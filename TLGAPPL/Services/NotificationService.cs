using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace TLGAPP.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<NotificationService> _logger;
        private readonly string _projectId;

        public NotificationService(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<NotificationService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;

            // --- بداية التعديل ---
            // نستخدم ?? لنرمي استثناءً إذا كانت القيمة null، مما يضمن أن _projectId لن تكون null أبدًا
            _projectId = _configuration["Firebase:ProjectId"]
                ?? throw new InvalidOperationException("Firebase ProjectId is not configured in appsettings.json.");
            // --- نهاية التعديل ---
        }

        public async Task SendNotificationAsync(string deviceToken, string title, string body)
        {
            // لا حاجة للتحقق من _projectId هنا لأنه تم التحقق منه في المُنشئ
            try
            {
                string accessToken = await GetAccessTokenAsync();
                var httpClient = _httpClientFactory.CreateClient();

                var fcmEndpoint = $"https://fcm.googleapis.com/v1/projects/{_projectId}/messages:send";
                var request = new HttpRequestMessage(HttpMethod.Post, fcmEndpoint);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                var payload = new
                {
                    message = new
                    {
                        token = deviceToken,
                        notification = new { title, body }
                    }
                };

                string jsonPayload = JsonSerializer.Serialize(payload);
                request.Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                var response = await httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogError("Failed to send push notification. Status: {StatusCode}, Response: {Response}", response.StatusCode, errorContent);
                }
                else
                {
                    _logger.LogInformation("Push notification sent successfully to token {Token}", deviceToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while sending push notification.");
            }
        }

        private async Task<string> GetAccessTokenAsync()
        {
            var keyFilePath = Path.Combine(AppContext.BaseDirectory, "service-account-key.json");
            if (!File.Exists(keyFilePath))
            {
                throw new FileNotFoundException("Firebase service account key file not found.", keyFilePath);
            }

            await using var stream = new FileStream(keyFilePath, FileMode.Open, FileAccess.Read);
            var credential = GoogleCredential.FromStream(stream)
                .CreateScoped("https://www.googleapis.com/auth/firebase.messaging");

            return await credential.UnderlyingCredential.GetAccessTokenForRequestAsync();
        }
    }
}