using System.Threading.Tasks;

namespace TLGAPP.Services
{
    // نموذج لنتيجة عملية Flexy
    public record FlexyResult(bool Succeeded, string Message);

    public interface IFlexyService
    {
        // دالة لتنفيذ عملية Flexy
        Task<FlexyResult> SendFlexyAsync(string phoneNumber, int amount, int userId);
    }
}
