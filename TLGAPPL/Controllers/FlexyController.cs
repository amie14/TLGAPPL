using Microsoft.AspNetCore.Authentication.JwtBearer; // <-- إضافة جديدة
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;
using TLGAPP.Services;

namespace TLGAPP.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    // --- بداية الجزء المُعدل ---
    // تحديد نظام المصادقة بشكل صريح
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    // --- نهاية الجزء المُعدل ---
    public class FlexyController : ControllerBase
    {
        private readonly IFlexyService _flexyService;

        public FlexyController(IFlexyService flexyService)
        {
            _flexyService = flexyService;
        }

        [HttpPost("send")]
        public async Task<IActionResult> SendFlexy(FlexyRequestModel model)
        {
            var userIdString = User.FindFirstValue("uid");
            if (!int.TryParse(userIdString, out int userId))
            {
                return Unauthorized("Invalid user ID in token.");
            }

            var result = await _flexyService.SendFlexyAsync(model.PhoneNumber, model.Amount, userId);

            if (!result.Succeeded)
            {
                return BadRequest(new { message = result.Message });
            }

            return Ok(new { message = result.Message });
        }
    }

    public class FlexyRequestModel
    {
        public required string PhoneNumber { get; set; }
        public required int Amount { get; set; }
    }
}
