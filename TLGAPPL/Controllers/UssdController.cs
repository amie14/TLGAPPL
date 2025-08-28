using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;
using TLGAPP.Services;
using TLGAPP.Models;
using System;

namespace TLGAPP.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class UssdController : ControllerBase
    {
        private readonly IUssdRequestQueue _queue;

        public UssdController(IUssdRequestQueue queue)
        {
            _queue = queue;
        }

        [HttpPost("send")]
        public async Task<IActionResult> SendUssdCommand([FromBody] UssdStartRequest request)
        {
            var userIdString = User.FindFirstValue("uid");
            if (!int.TryParse(userIdString, out int userId))
            {
                return Unauthorized("Invalid or missing user ID in token.");
            }

            try
            {
                // --- بداية الجزء المُعدل ---
                // إنشاء كائن العملية بجميع التفاصيل
                var transaction = new Transaction
                {
                    UserId = userId,
                    UssdCommand = request.Command,
                    Timestamp = DateTime.UtcNow,
                    Result = "Processing..." // حالة أولية
                };

                // إضافة كائن العملية بالكامل إلى طابور الانتظار
                string result = await _queue.EnqueueRequest(transaction);
                // --- نهاية الجزء المُعدل ---

                var isFinal = !IsInteractiveResponse(result);

                var response = new UssdApiResponse
                {
                    IsFinal = isFinal,
                    SessionId = isFinal ? null : "session-placeholder",
                    Message = result
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }

        private bool IsInteractiveResponse(string response)

        // هذا مجرد مثال. يجب تكييف هذا المنطق بناءً على الرسائل
        // الفعلية التي تصل من شركة الاتصالات الخاصة بك.
        // إذا كانت الرسالة تحتوي على قائمة مرقمة، فمن المحتمل أنها تفاعلية.
        {
            return response.Contains("1.") && response.Contains("2.");
        }
    }
}
