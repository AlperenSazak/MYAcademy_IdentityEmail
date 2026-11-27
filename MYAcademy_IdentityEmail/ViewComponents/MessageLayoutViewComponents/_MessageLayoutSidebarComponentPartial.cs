using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;

namespace MYAcademy_IdentityEmail.ViewComponents.MessageLayoutViewComponents
{
    public class _MessageLayoutSidebarComponentPartial : ViewComponent
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        public _MessageLayoutSidebarComponentPartial(EmailContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var model = new SidebarViewModel
            {
                Categories = await _context.Categories.AsNoTracking().OrderBy(c => c.CategoryName).ToListAsync()
            };

            var user = await _userManager.GetUserAsync(UserClaimsPrincipal);
            var email = user?.Email;
            if (!string.IsNullOrEmpty(email))
            {
                var messages = _context.Messages.AsNoTracking();

                model.UnreadCount = await messages.CountAsync(m => m.ReceiverEmail == email && !m.IsDraft && !m.IsTrashedByReceiver && !m.IsRead);
                model.StarredCount = await messages.CountAsync(m => m.ReceiverEmail == email && !m.IsDraft && !m.IsTrashedByReceiver && m.IsFavorite);
                model.DraftCount = await messages.CountAsync(m => m.SenderEmail == email && m.IsDraft && !m.IsTrashedBySender);
                model.TrashCount = await messages.CountAsync(m =>
                    (m.ReceiverEmail == email && !m.IsDraft && m.IsTrashedByReceiver) ||
                    (m.SenderEmail == email && m.IsTrashedBySender));
            }

            return View(model);
        }
    }
}
