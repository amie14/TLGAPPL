using System;
using System.Threading.Tasks;

namespace TLGAPP.Models
{
    // Enum to represent the state of a USSD session
    public enum UssdSessionState
    {
        Started,
        WaitingForConfirmation,
        Completed,
        Failed,
        TimedOut
    }

    public class UssdSession
    {
        public string SessionId { get; }
        public Transaction InitialTransaction { get; }
        public UssdSessionState State { get; set; }
        public DateTime StartTime { get; }

        // TaskCompletionSource to signal when the session is complete
        private readonly TaskCompletionSource<string> _completionSource;

        public UssdSession(Transaction transaction)
        {
            SessionId = Guid.NewGuid().ToString();
            InitialTransaction = transaction;
            State = UssdSessionState.Started;
            StartTime = DateTime.UtcNow;
            _completionSource = new TaskCompletionSource<string>();
        }

        public Task<string> WaitForCompletion()
        {
            return _completionSource.Task;
        }

        public void Complete(string finalResult)
        {
            State = UssdSessionState.Completed;
            _completionSource.TrySetResult(finalResult);
        }

        public void Fail(string reason)
        {
            State = UssdSessionState.Failed;
            _completionSource.TrySetException(new Exception(reason));
        }

        public void Timeout()
        {
            State = UssdSessionState.TimedOut;
            _completionSource.TrySetException(new TimeoutException("USSD session timed out."));
        }
    }
}
