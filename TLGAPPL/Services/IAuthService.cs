using System.Threading.Tasks;
using TLGAPP.Models;

namespace TLGAPP.Services
{
    // نماذج النتائج
    public record RegistrationResult(bool Succeeded, string Message, string? ErrorCode = null);
    public record LoginResult(bool Succeeded, string? Token, string? Message, string? ErrorCode = null);
    // --- بداية الإضافة الجديدة ---
    public record PasswordResetResult(bool Succeeded, string Message);
    // --- نهاية الإضافة الجديدة ---


    public interface IAuthService
    {
        Task<RegistrationResult> RequestRegistrationAsync(string username, string password, string phoneNumber, string email);

        Task<LoginResult> LoginAsync(string phoneNumber, string password);

        // --- بداية الإضافة الجديدة ---
        Task<PasswordResetResult> ForgotPasswordAsync(string email);
        Task<PasswordResetResult> ResetPasswordAsync(string email, string token, string newPassword);
        // --- نهاية الإضافة الجديدة ---

        // هذه الدالة قديمة ويمكن حذفها لاحقًا
        Task<User?> RegisterAsync(string username, string password);
    }
}
