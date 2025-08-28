using System.Threading.Tasks;

namespace TLGAPP.Services
{
    public interface IMailService
    {
        Task SendEmailAsync(string toEmail, string subject, string body);
    }
}
