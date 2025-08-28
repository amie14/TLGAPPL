using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TLGAPP.Models
{
    public class User
    {
        public int UserId { get; set; }

        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        // --- بداية الإضافة الجديدة ---
        // حقل لتخزين ختم الأمان لإبطال رموز الدخول
        public string? SecurityStamp { get; set; }
        // --- نهاية الإضافة الجديدة ---
        public string? FcmToken { get; set; }

        public string Status { get; set; } = "Pending";

        public string Role { get; set; } = "User";

        public DateTime CreatedAt { get; set; }

        public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    }
}
