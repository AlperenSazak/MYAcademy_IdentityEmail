using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;

namespace MYAcademy_IdentityEmail.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        public DashboardController(EmailContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user?.Email == null) return Challenge();
            var email = user.Email;

            var messages = _context.Messages.AsNoTracking();

            var inbox = messages.Where(m => m.ReceiverEmail == email && !m.IsDraft && !m.IsTrashedByReceiver);
            var sent = messages.Where(m => m.SenderEmail == email && !m.IsDraft && !m.IsTrashedBySender);
            var drafts = messages.Where(m => m.SenderEmail == email && m.IsDraft && !m.IsTrashedBySender);

            var model = new DashboardViewModel
            {
                FullName = $"{user.Name} {user.Surname}".Trim(),
                InboxCount = await inbox.CountAsync(),
                SentCount = await sent.CountAsync(),
                UnreadCount = await inbox.CountAsync(m => !m.IsRead),
                StarredCount = await inbox.CountAsync(m => m.IsFavorite),
                DraftCount = await drafts.CountAsync(),
                LatestMessages = await inbox.Include(m => m.Category)
                                            .OrderByDescending(m => m.SendDate).Take(5).ToListAsync()
            };
            if (string.IsNullOrWhiteSpace(model.FullName)) model.FullName = user.UserName ?? "";

            // Kategori dağılımı (gelen kutusundaki mesajlara göre)
            var byCat = await inbox.GroupBy(m => m.CategoryId)
                                   .Select(g => new { CategoryId = g.Key, Count = g.Count() })
                                   .ToListAsync();
            var names = await _context.Categories.AsNoTracking()
                                      .ToDictionaryAsync(c => c.CategoryId, c => c.CategoryName);
            var total = byCat.Sum(x => x.Count);

            model.Categories = byCat
                .Select(x => new CategoryStat
                {
                    Name = x.CategoryId.HasValue && names.TryGetValue(x.CategoryId.Value, out var n) ? n : "Kategorisiz",
                    Count = x.Count,
                    Percent = total == 0 ? 0 : (int)Math.Round(x.Count * 100.0 / total)
                })
                .OrderByDescending(x => x.Count)
                .ToList();

            return View(model);
        }
    }
}