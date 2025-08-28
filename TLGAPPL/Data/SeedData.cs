using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using TLGAPP.Models;

namespace TLGAPP.Data
{
    public static class SeedData
    {
        public static void Initialize(ApplicationDbContext context)
        {
            // ابحث عما إذا كان هناك أي مستخدم بصلاحية "Admin"
            if (context.Users.Any(u => u.Role == "Admin"))
            {
                return;  // قاعدة البيانات تحتوي على مدير بالفعل، لا تفعل شيئًا
            }

            // إذا لم يكن هناك مدير، قم بإنشاء واحد جديد
            var adminUser = new User
            {
                Username = "admin",
                // قم بتغيير كلمة المرور هذه إلى كلمة مرور قوية وخاصة بك
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("1234"),
                Role = "Admin",

                // --- التعديل هنا ---
                Status = "Approved", // تعيين حالة المدير إلى مقبول تلقائيًا
                PhoneNumber = "N/A", // إضافة قيمة لحقل رقم الهاتف
                // --------------------

                CreatedAt = DateTime.UtcNow
            };

            context.Users.Add(adminUser);
            context.SaveChanges();
        }
    }
}