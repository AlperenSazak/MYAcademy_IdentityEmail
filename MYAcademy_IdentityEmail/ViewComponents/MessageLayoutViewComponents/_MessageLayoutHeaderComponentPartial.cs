using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;
using System.Globalization;

namespace MYAcademy_IdentityEmail.ViewComponents.MessageLayoutViewComponents
{
    public class _MessageLayoutHeaderComponentPartial : ViewComponent
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        public _MessageLayoutHeaderComponentPartial(EmailContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var model = new HeaderViewModel();
            var user = await _userManager.GetUserAsync(UserClaimsPrincipal);

            if (user != null)
            {
                var tr = new CultureInfo("tr-TR");
                static string First(string? s) => string.IsNullOrWhiteSpace(s) ? "" : s.Trim()[0].ToString();

                var full = $"{user.Name} {user.Surname}".Trim();
                model.FullName = string.IsNullOrWhiteSpace(full) ? (user.UserName ?? "") : full;
                model.UserName = user.UserName ?? "";
                model.Email = user.Email ?? "";
                model.ImageUrl = user.ImageUrl;

                var initials = (First(user.Name) + First(user.Surname)).ToUpper(tr);
                if (initials.Length == 0) initials = First(user.UserName).ToUpper(tr);
                model.Initials = initials.Length > 0 ? initials : "?";

                var email = model.Email;
                var unread = _context.Messages.AsNoTracking()
                    .Where(m => m.ReceiverEmail == email && !m.IsDraft && !m.IsTrashedByReceiver && !m.IsRead);

                model.UnreadCount = await unread.CountAsync();
                model.LatestUnread = await unread.OrderByDescending(m => m.SendDate).Take(3).ToListAsync();
            }

            return View(model);
        }
    }
}
