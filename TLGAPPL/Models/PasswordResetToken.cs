using System;
using System.ComponentModel.DataAnnotations;

namespace TLGAPP.Models
{
    public class PasswordResetToken
    {
        [Key] // المفتاح الأساسي للجدول
        public int Id { get; set; }

        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Token { get; set; } = string.Empty;

        [Required]
        public DateTime ExpiryDate { get; set; }
    }
}
