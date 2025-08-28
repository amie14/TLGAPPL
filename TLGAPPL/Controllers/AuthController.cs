using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using TLGAPP.Services;

namespace TLGAPP.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("request-registration")]
        public async Task<IActionResult> RequestRegistration(RegistrationRequestModel model)
        {
            var result = await _authService.RequestRegistrationAsync(model.Username, model.Password, model.PhoneNumber, model.Email);

            if (!result.Succeeded)
            {
                return BadRequest(new { message = result.Message, errorCode = result.ErrorCode });
            }

            return Ok(new { message = result.Message });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest model)
        {
            var result = await _authService.LoginAsync(model.PhoneNumber, model.Password);

            if (!result.Succeeded)
            {
                return Unauthorized(new { message = result.Message, errorCode = result.ErrorCode });
            }

            return Ok(new { token = result.Token });
        }

        // --- بداية الإضافة الجديدة ---
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest model)
        {
            var result = await _authService.ForgotPasswordAsync(model.Email);
            if (!result.Succeeded)
            {
                // حتى لو فشل (مثلاً الإيميل غير موجود)، نرسل رد نجاح لمنع كشف الإيميلات المسجلة
                return Ok(new { message = result.Message });
            }
            return Ok(new { message = result.Message });
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequest model)
        {
            var result = await _authService.ResetPasswordAsync(model.Email, model.Token, model.NewPassword);
            if (!result.Succeeded)
            {
                return BadRequest(new { message = result.Message });
            }
            return Ok(new { message = result.Message });
        }
        // --- نهاية الإضافة الجديدة ---

        // هذه الدالة قديمة ويمكن حذفها لاحقًا
        [HttpPost("register")]
        public async Task<IActionResult> Register(LoginRequest model)
        {
            var user = await _authService.RegisterAsync(model.PhoneNumber, model.Password);

            if (user == null)
            {
                return BadRequest(new { message = "Username already exists" });
            }

            return Ok(new { message = "User registered successfully" });
        }
    }

    // --- نماذج الطلبات ---
    public class RegistrationRequestModel
    {
        public required string Username { get; set; }
        public required string Password { get; set; }
        public required string PhoneNumber { get; set; }
        public required string Email { get; set; }
    }

    public class LoginRequest
    {
        public required string PhoneNumber { get; set; }
        public required string Password { get; set; }
    }

    // --- بداية الإضافة الجديدة ---
    public class ForgotPasswordRequest
    {
        public required string Email { get; set; }
    }

    public class ResetPasswordRequest
    {
        public required string Email { get; set; }
        public required string Token { get; set; }
        public required string NewPassword { get; set; }
    }
    // --- نهاية الإضافة الجديدة ---
}
