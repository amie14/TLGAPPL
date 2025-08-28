using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using TLGAPP.Data;

namespace TLGAPP.Middleware
{
    public class ValidateSecurityStampMiddleware
    {
        private readonly RequestDelegate _next;

        public ValidateSecurityStampMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, ApplicationDbContext dbContext)
        {
            var user = context.User;

            // تحقق فقط إذا كان المستخدم مصادقًا عليه
            if (user.Identity?.IsAuthenticated == true)
            {
                // استخراج هوية المستخدم والختم من رمز الدخول
                var userIdClaim = user.FindFirstValue("uid");
                var tokenStamp = user.FindFirstValue("ss");

                if (int.TryParse(userIdClaim, out int userId) && tokenStamp != null)
                {
                    // جلب الختم الحالي من قاعدة البيانات
                    var userFromDb = await dbContext.Users
                        .AsNoTracking()
                        .FirstOrDefaultAsync(u => u.UserId == userId);

                    // إذا لم يتطابق الختمان، فهذا يعني أن الجلسة قد تم إبطالها
                    if (userFromDb == null || userFromDb.SecurityStamp != tokenStamp)
                    {
                        // رفض الطلب وإرسال رمز 401
                        context.Response.StatusCode = 401; // Unauthorized
                        await context.Response.WriteAsync("Invalid session. Please log in again.");
                        return;
                    }
                }
            }

            // إذا كان كل شيء على ما يرام، اسمح للطلب بالمرور
            await _next(context);
        }
    }
}
