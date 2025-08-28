using System.Threading.Tasks;

namespace TLGAPP.Services
{
    public interface INotificationService
    {
        Task SendNotificationAsync(string deviceToken, string title, string body);
    }
}