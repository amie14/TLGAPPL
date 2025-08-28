// داخل ملف Security/ApiKeyAuthAttribute.cs

using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace TLGAPP.Security
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class ApiKeyAuthAttribute : Attribute, IAsyncActionFilter
    {
        private const string ApiKeyHeaderName = "X-API-Key";

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            // احصل على إعدادات التطبيق للوصول إلى المفتاح السري
            var configuration = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
            var apiKey = configuration.GetValue<string>("Security:ApiKey");

            // --- تمت إضافة هذا التحقق ---
            if (apiKey == null)
            {
                // هذا خطأ فادح في إعدادات الخادم
                context.Result = new UnauthorizedObjectResult("API Key is not configured on the server.");
                return;
            }
            // --------------------------

            // حاول قراءة المفتاح من رأس الطلب (Header)
            if (!context.HttpContext.Request.Headers.TryGetValue(ApiKeyHeaderName, out var potentialApiKey))
            {
                context.Result = new UnauthorizedObjectResult("API Key was not provided.");
                return;
            }

            // قارن المفتاح القادم مع المفتاح الصحيح
            if (!apiKey.Equals(potentialApiKey))
            {
                context.Result = new UnauthorizedObjectResult("Invalid API Key.");
                return;
            }

            // إذا كان المفتاح صحيحًا، اسمح للطلب بالمرور إلى الـ Controller
            await next();
        }
    }
}