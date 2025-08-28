using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TLGAPP.Data;
using TLGAPP.Models;

namespace TLGAPP.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class PendingUsersModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public PendingUsersModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public IList<User> PendingUsersList { get; set; } = new List<User>();

        // --- بداية الإضافة الجديدة ---
        [BindProperty(SupportsGet = true)]
        public string? CurrentSearchTerm { get; set; }
        // --- نهاية الإضافة الجديدة ---


        // دالة لجلب المستخدمين قيد المراجعة عند تحميل الصفحة
        public async Task OnGetAsync(string? searchTerm)
        {
            // --- بداية الجزء المُعدل ---
            CurrentSearchTerm = searchTerm;

            // ابدأ بالاستعلام الأساسي للمستخدمين قيد المراجعة
            var query = _context.Users.Where(u => u.Status == "Pending").AsQueryable();

            // إذا كان هناك مصطلح بحث، قم بتصفية النتائج
            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(u => u.PhoneNumber.Contains(searchTerm) || u.Email.Contains(searchTerm));
            }

            PendingUsersList = await query.ToListAsync();
            // --- نهاية الجزء المُعدل ---
        }

        // دالة يتم استدعاؤها عند الضغط على زر "قبول"
        public async Task<IActionResult> OnPostApproveAsync(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                user.Status = "Approved";
                await _context.SaveChangesAsync();
            }
            return RedirectToPage(); // أعد تحميل الصفحة
        }

        // دالة يتم استدعاؤها عند الضغط على زر "رفض"
        public async Task<IActionResult> OnPostRejectAsync(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                user.Status = "Rejected";
                await _context.SaveChangesAsync();
            }
            return RedirectToPage(); // أعد تحميل الصفحة
        }
    }
}
