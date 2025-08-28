using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Threading.Tasks;
using TLGAPP.Data;

namespace TLGAPP.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public UsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost("fcm-token")]
        public async Task<IActionResult> UpdateFcmToken([FromBody] FcmTokenRequest request)
        {
            var userIdString = User.FindFirstValue("uid");
            if (!int.TryParse(userIdString, out int userId))
            {
                return Unauthorized("Invalid user ID in token.");
            }

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return NotFound("User not found.");
            }

            user.FcmToken = request.Token;
            await _context.SaveChangesAsync();

            return Ok(new { message = "FCM token updated successfully." });
        }
    }

    public class FcmTokenRequest
    {
        // --- بداية التعديل ---
        // استخدام 'required' يحل التحذير ويحافظ على أن الخاصية إلزامية
        public required string Token { get; set; }
        // --- نهاية التعديل ---
    }
}