namespace TLGAPP.Models
{
    // هذا الكلاس يستخدم لبدء جلسة USSD جديدة
    public class UssdStartRequest
    {
        public required string Command { get; set; }
    }

    // هذا الكلاس يستخدم للرد على جلسة USSD قائمة
    public class UssdReplyRequest
    {
        public required string SessionId { get; set; }
        public required string ReplyMessage { get; set; }
    }

    // هذا هو كلاس الاستجابة الموحد الذي سيعيده الخادم دائمًا
    public class UssdApiResponse
    {
        // هل هذه هي الرسالة النهائية أم قائمة تتطلب ردًا؟
        public bool IsFinal { get; set; }

        // معرّف الجلسة (سيكون null إذا كانت الرسالة نهائية)
        public string? SessionId { get; set; }

        // نص الرسالة القادمة من المودم
        public required string Message { get; set; }
    }
}