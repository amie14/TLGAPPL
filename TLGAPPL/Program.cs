using Serilog;
using TLGAPP.Services;
using TLGAPP.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.OpenApi.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using TLGAPP.Middleware;
using TLGAPP.Settings;
using System.Threading;

var logPath = Path.Combine(AppContext.BaseDirectory, "logs", "tlgapp_log.txt");
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console()
    .WriteTo.File(logPath, rollingInterval: RollingInterval.Day)
    .CreateBootstrapLogger();

Log.Information("Starting TLGAPPL Service Host...");

try
{
    var options = new WebApplicationOptions
    {
        Args = args,
        ContentRootPath = AppContext.BaseDirectory
    };

    var builder = WebApplication.CreateBuilder(options);

    builder.Host.UseSerilog();
    builder.Host.UseWindowsService();

    // تسجيل الخدمات
    builder.Services.AddMemoryCache();
    builder.Services.AddScoped<ISettingsService, SettingsService>();
    builder.Services.Configure<MailSettings>(builder.Configuration.GetSection("MailSettings"));
    builder.Services.AddTransient<IMailService, MailService>();
    builder.Services.AddScoped<IFlexyService, FlexyService>();

    builder.Services.AddSingleton<UssdService>();
    builder.Services.AddHostedService(provider => provider.GetRequiredService<UssdService>());
    builder.Services.AddSingleton<IUssdSessionManager, UssdSessionManager>();

    builder.Services.AddSingleton(new SemaphoreSlim(1, 1));

    builder.Services.AddLocalization();

    var dataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
    if (!Directory.Exists(dataDirectory))
    {
        Directory.CreateDirectory(dataDirectory);
    }
    var dbPath = Path.Combine(dataDirectory, "tlgapp.db");
    var connectionString = $"Data Source={dbPath}";

    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlite(connectionString));

    builder.Services.AddScoped<IAuthService, AuthService>();

    builder.Services.AddHttpClient();
    builder.Services.AddScoped<INotificationService, NotificationService>();

    // --- بداية الإضافة الجديدة ---
    // تسجيل خدمة تهيئة قاعدة البيانات لتعمل في الخلفية
    builder.Services.AddHostedService<DbInitializerService>();
    // --- نهاية الإضافة الجديدة ---

    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(options =>
        {
            options.LoginPath = "/Admin/Login";
            options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        })
        .AddJwtBearer(options =>
        {
            var jwtKey = builder.Configuration["Jwt:Key"];
            if (string.IsNullOrEmpty(jwtKey))
            {
                throw new InvalidOperationException("JWT Key is not configured.");
            }
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidAudience = builder.Configuration["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
            };
        });

    builder.Services.AddControllers();
    builder.Services.AddRazorPages();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo { Title = "TLGAPPL API", Version = "v1" });
        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
            Name = "Authorization",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.Http,
            Scheme = "bearer"
        });
        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                new string[] {}
            }
        });
    });

    var app = builder.Build();

    // --- تم حذف منطق تهيئة قاعدة البيانات من هنا ---

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseStaticFiles();
    app.UseRouting();
    app.UseMiddleware<DatabaseReadyMiddleware>();
    app.UseAuthentication();
    app.UseMiddleware<ValidateSecurityStampMiddleware>();
    app.UseAuthorization();
    app.MapRazorPages();
    app.MapControllers();

    Log.Information("Application built successfully. Running now.");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}