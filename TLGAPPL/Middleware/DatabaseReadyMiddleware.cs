using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace TLGAPP.Middleware
{
    public class DatabaseReadyMiddleware
    {
        private readonly RequestDelegate _next;

        public DatabaseReadyMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // تحقق من الجاهزية فقط للطلبات التي تحتاج لقاعدة البيانات (API and Admin)
            if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/Admin"))
            {
                if (!AppHealth.IsDatabaseReady)
                {
                    // إذا لم تكن قاعدة البيانات جاهزة، أرجع رمز "الخدمة غير متاحة"
                    context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    await context.Response.WriteAsync("Service is starting up, please try again in a moment.");
                    return; // أوقف الطلب هنا
                }
            }

            // إذا كانت جاهزة، اسمح للطلب بالمرور
            await _next(context);
        }
    }
}