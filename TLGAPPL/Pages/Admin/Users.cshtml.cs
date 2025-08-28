using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System; // إضافة جديدة لاستخدام Guid
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TLGAPP.Data;
using TLGAPP.Models;

namespace TLGAPP.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class UsersModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public UsersModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public IList<User> UserList { get; set; } = new List<User>();

        [BindProperty(SupportsGet = true)]
        public string? CurrentSearchTerm { get; set; }

        public async Task OnGetAsync(string? searchTerm)
        {
            CurrentSearchTerm = searchTerm;

            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(u =>
                    u.Username.Contains(searchTerm) ||
                    u.PhoneNumber.Contains(searchTerm) ||
                    u.Email.Contains(searchTerm));
            }

            UserList = await query.AsNoTracking().ToListAsync();
        }

        // دالة لحظر المستخدم
        public async Task<IActionResult> OnPostBlockAsync(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null && user.Role != "Admin")
            {
                user.Status = "Blocked";
                // --- بداية الإضافة الجديدة ---
                // تغيير ختم الأمان لإبطال جميع الجلسات الحالية
                user.SecurityStamp = Guid.NewGuid().ToString();
                // --- نهاية الإضافة الجديدة ---
                await _context.SaveChangesAsync();
            }
            return RedirectToPage();
        }

        // دالة لفك حظر المستخدم
        public async Task<IActionResult> OnPostUnblockAsync(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null && user.Role != "Admin")
            {
                user.Status = "Approved";
                // --- بداية الإضافة الجديدة ---
                // تغيير ختم الأمان كإجراء أمني إضافي
                user.SecurityStamp = Guid.NewGuid().ToString();
                // --- نهاية الإضافة الجديدة ---
                await _context.SaveChangesAsync();
            }
            return RedirectToPage();
        }

        // دالة لحذف المستخدم
        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null && user.Role != "Admin")
            {
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
            }
            return RedirectToPage();
        }
    }
}
