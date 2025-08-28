using Microsoft.EntityFrameworkCore;
using TLGAPP.Models;

namespace TLGAPP.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        // تحديد الجداول التي ستكون في قاعدة البيانات
        public DbSet<User> Users { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }

        // --- بداية الإضافة الجديدة ---
        // إضافة جدول جديد لتخزين إعدادات التطبيق
        public DbSet<AppSetting> AppSettings { get; set; }
        // --- نهاية الإضافة الجديدة ---
    }
}
