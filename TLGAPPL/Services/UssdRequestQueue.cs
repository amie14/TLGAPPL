using System.Collections.Concurrent;
using System.Threading.Tasks;
using TLGAPP.Models; // <-- إضافة جديدة

namespace TLGAPP.Services
{
    // هذا الكلاس يمثل الطلب الواحد في الطابور
    public class UssdQueueItem
    {
        // --- بداية الجزء المُعدل ---
        // الآن سيحتوي العنصر على كائن العملية بالكامل
        public Transaction Transaction { get; }
        // --- نهاية الجزء المُعدل ---
        public TaskCompletionSource<string> TaskCompletionSource { get; }

        public UssdQueueItem(Transaction transaction)
        {
            Transaction = transaction;
            TaskCompletionSource = new TaskCompletionSource<string>();
        }
    }

    // هذه هي واجهة خدمة قائمة الانتظار الرئيسية
    public interface IUssdRequestQueue
    {
        // --- بداية الجزء المُعدل ---
        // تم تعديل الدالة لتقبل كائن العملية بالكامل
        Task<string> EnqueueRequest(Transaction transaction);
        // --- نهاية الجزء المُعدل ---
        UssdQueueItem? DequeueRequest();
    }

    public class UssdRequestQueue : IUssdRequestQueue
    {
        private readonly ConcurrentQueue<UssdQueueItem> _queue = new();

        public Task<string> EnqueueRequest(Transaction transaction)
        {
            var item = new UssdQueueItem(transaction);
            _queue.Enqueue(item);
            return item.TaskCompletionSource.Task;
        }

        public UssdQueueItem? DequeueRequest()
        {
            _queue.TryDequeue(out var item);
            return item;
        }
    }
}
