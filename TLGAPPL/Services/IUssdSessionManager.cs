using System.Threading.Tasks;
using TLGAPP.Models;

namespace TLGAPP.Services
{
    public interface IUssdSessionManager
    {
        Task<string> StartShortSessionAsync(Transaction transaction);
        void HandleIncomingUssdMessage(string message);
        void HandleFinalSmsResult(string finalSmsText);
        UssdSession? FindActiveSession();
    }
}