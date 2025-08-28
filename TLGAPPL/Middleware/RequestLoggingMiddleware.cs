using Microsoft.AspNetCore.Http;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace TLGAPP.Middleware // <-- تم تصحيح اسم النطاق هنا
{
    public class AcceptLanguageHeaderMiddleware
    {
        private readonly RequestDelegate _next;

        public AcceptLanguageHeaderMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var supportedCultures = new[] { "en-US", "fr-FR" };
            var defaultCulture = "en-US";

            if (context.Request.Headers.TryGetValue("Accept-Language", out var languagesHeader))
            {
                var languages = languagesHeader.ToString()
                    .Split(',')
                    .Select(x => x.Split(';')[0].Trim())
                    .ToList();

                var preferredLanguage = languages.FirstOrDefault(lang =>
                    supportedCultures.Any(sc => sc.Equals(lang, System.StringComparison.OrdinalIgnoreCase) || sc.StartsWith(lang, System.StringComparison.OrdinalIgnoreCase)));

                var cultureInfo = new CultureInfo(preferredLanguage ?? defaultCulture);

                CultureInfo.CurrentCulture = cultureInfo;
                CultureInfo.CurrentUICulture = cultureInfo;
            }

            await _next(context);
        }
    }
}
