using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;
using TLGAPP.Data;
using TLGAPP.Middleware;

namespace TLGAPP.Services
{
    // هذه الخدمة تعمل مرة واحدة فقط عند بدء تشغيل التطبيق
    public class DbInitializerService : IHostedService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<DbInitializerService> _logger;

        public DbInitializerService(IServiceProvider serviceProvider, ILogger<DbInitializerService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Database Initializer Service is starting.");

            // تشغيل تهيئة قاعدة البيانات في مهمة خلفية لتجنب حظر بدء التشغيل
            _ = Task.Run(async () =>
            {
                try
                {
                    // إنشاء نطاق جديد لأن DbContext مسجل كـ Scoped
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                        _logger.LogInformation("Applying migrations...");
                        await dbContext.Database.MigrateAsync(cancellationToken);
                        _logger.LogInformation("Migrations applied successfully.");

                        _logger.LogInformation("Seeding initial data...");
                        SeedData.Initialize(dbContext);
                        AppHealth.IsDatabaseReady = true;
                        _logger.LogInformation("Database is now ready to accept requests.");


                        _logger.LogInformation("Data seeding completed.");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogCritical(ex, "A fatal error occurred during database initialization in the background.");
                }
            }, cancellationToken);

            // إرجاع التحكم فورًا للسماح للخدمة الرئيسية بالبدء
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            // لا حاجة للقيام بأي شيء عند الإيقاف
            return Task.CompletedTask;
        }
    }
}