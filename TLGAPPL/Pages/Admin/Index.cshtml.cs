using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using TLGAPP.Data;

namespace TLGAPP.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public IndexModel(ApplicationDbContext context)
        {
            _context = context;
        }

        // --- بداية الإضافة الجديدة ---
        public int TotalUsers { get; set; }
        public int ApprovedUsers { get; set; }
        public int PendingUsers { get; set; }
        public int BlockedUsers { get; set; }
        // --- نهاية الإضافة الجديدة ---

        public async Task OnGetAsync()
        {
            // --- بداية الجزء المُعدل ---
            // حساب الإحصائيات من قاعدة البيانات
            TotalUsers = await _context.Users.CountAsync();
            ApprovedUsers = await _context.Users.CountAsync(u => u.Status == "Approved");
            PendingUsers = await _context.Users.CountAsync(u => u.Status == "Pending");
            BlockedUsers = await _context.Users.CountAsync(u => u.Status == "Blocked");
            // --- نهاية الجزء المُعدل ---
        }
    }
}
