using System;
using System.ComponentModel.DataAnnotations;

namespace TLGAPP.Models
{
    public class Transaction
    {
        public int TransactionId { get; set; }

        [Display(Name = "Target Phone Number")]
        public string? TargetPhoneNumber { get; set; } // رقم الهاتف المستلم

        [Display(Name = "Amount (DZD)")]
        public int? Amount { get; set; } // المبلغ المرسل

        // --- بداية الإضافة الجديدة ---
        [Required]
        public string Status { get; set; } = "Processing"; // الحالة: Processing, Success, Failed
        // --- نهاية الإضافة الجديدة ---

        [Display(Name = "Full USSD Command")]
        public string UssdCommand { get; set; } = string.Empty; // الأمر الكامل الذي تم إرساله

        public string Result { get; set; } = string.Empty;

        public DateTime Timestamp { get; set; }

        // Foreign Key to the User table
        public int UserId { get; set; }
        public virtual User User { get; set; } = null!;
    }
}