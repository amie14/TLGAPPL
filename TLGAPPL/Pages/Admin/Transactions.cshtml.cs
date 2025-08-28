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
    public class TransactionsModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public TransactionsModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public IList<Transaction> TransactionList { get; set; } = new List<Transaction>();

        [BindProperty(SupportsGet = true)]
        public string? SearchTerm { get; set; }

        public async Task OnGetAsync()
        {
            var query = _context.Transactions
                                  .Include(t => t.User) // تضمين بيانات المستخدم المرتبطة
                                  .AsQueryable();

            if (!string.IsNullOrEmpty(SearchTerm))
            {
                query = query.Where(t =>
                    (t.TargetPhoneNumber != null && t.TargetPhoneNumber.Contains(SearchTerm)) ||
                    t.User.Username.Contains(SearchTerm) ||
                    t.User.PhoneNumber.Contains(SearchTerm) ||
                    t.User.Email.Contains(SearchTerm));
            }

            // ترتيب النتائج من الأحدث إلى الأقدم
            TransactionList = await query.OrderByDescending(t => t.Timestamp).ToListAsync();
        }
    }
}