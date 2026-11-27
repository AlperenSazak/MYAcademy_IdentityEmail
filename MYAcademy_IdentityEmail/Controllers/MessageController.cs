using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Ganss.Xss;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;
using MYAcademy_IdentityEmail.Services;

namespace MYAcademy_IdentityEmail.Controllers
{
    [Authorize]
    public class MessageController : Controller
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailService _emailService;
        private readonly ILogger<MessageController> _logger;

        public MessageController(EmailContext context, UserManager<AppUser> userManager,
                                 IEmailService emailService, ILogger<MessageController> logger)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
            _logger = logger;
        }

        private async Task<string> CurrentEmailAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            return user?.Email ?? string.Empty;
        }

        // ---------- Listeler (yalnızca oturum açan kullanıcının mesajları) ----------

        public async Task<IActionResult> Inbox()
        {
            var email = await CurrentEmailAsync();
            var values = await _context.Messages.AsNoTracking()
                .Include(m => m.Category)
                .Where(m => m.ReceiverEmail == email && !m.IsDraft && !m.IsTrashedByReceiver)
                .OrderByDescending(m => m.SendDate)
                .ToListAsync();
            return View(values);
        }

        public async Task<IActionResult> Sendbox()
        {
            var email = await CurrentEmailAsync();
            var values = await _context.Messages.AsNoTracking()
                .Include(m => m.Category)
                .Where(m => m.SenderEmail == email && !m.IsDraft && !m.IsTrashedBySender)
                .OrderByDescending(m => m.SendDate)
                .ToListAsync();
            return View(values);
        }

        // ---------- Mesaj detayı ----------

        public async Task<IActionResult> Detail(int id)
        {
            var email = await CurrentEmailAsync();
            var message = await _context.Messages.Include(m => m.Category)
                .FirstOrDefaultAsync(m => m.MessageId == id);

            if (message == null) return NotFound();

            var isReceiver = message.ReceiverEmail == email && !message.IsDraft && !message.IsTrashedByReceiver;
            var isSender = message.SenderEmail == email && !message.IsDraft && !message.IsTrashedBySender;

            if (!isReceiver && !isSender) return NotFound();

            if (isReceiver && !message.IsRead)
            {
                message.IsRead = true;
                await _context.SaveChangesAsync();
            }

            var senderUser = await _userManager.FindByEmailAsync(message.SenderEmail);
            var senderName = senderUser != null ? $"{senderUser.Name} {senderUser.Surname}".Trim() : "";
            if (string.IsNullOrWhiteSpace(senderName)) senderName = message.SenderEmail.Split('@')[0];

            ViewBag.IsReceiver = isReceiver;
            ViewBag.SenderName = senderName;
            ViewBag.Menu = isReceiver ? "inbox" : "sent";
            ViewBag.BackAction = isReceiver ? "Inbox" : "Sendbox";
            ViewBag.BackText = isReceiver ? "Gelen Kutusu" : "Gönderilenler";
            ViewBag.SafeBody = new HtmlSanitizer().Sanitize(message.MessageDetail ?? "");

            return View(message);
        }

        // ---------- Liste işlemleri (Inbox JS'i çağırır) ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStar(int id, bool starred)
        {
            var email = await CurrentEmailAsync();
            var message = await _context.Messages
                .FirstOrDefaultAsync(m => m.MessageId == id && m.ReceiverEmail == email && !m.IsDraft);
            if (message == null) return NotFound();

            message.IsFavorite = starred;
            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> MarkAsRead(int[] ids) => UpdateInboxAsync(ids, m => m.IsRead = true);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> MarkAsUnread(int[] ids) => UpdateInboxAsync(ids, m => m.IsRead = false);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> MoveToTrash(int[] ids) => UpdateInboxAsync(ids, m => m.IsTrashedByReceiver = true);

        private async Task<IActionResult> UpdateInboxAsync(int[] ids, Action<Message> change)
        {
            if (ids == null || ids.Length == 0) return BadRequest();

            var email = await CurrentEmailAsync();
            var items = await _context.Messages
                .Where(m => ids.Contains(m.MessageId) && m.ReceiverEmail == email && !m.IsDraft)
                .ToListAsync();

            foreach (var m in items) change(m);
            await _context.SaveChangesAsync();
            return Ok();
        }

        // ---------- Taslaklar / Yıldızlı / Çöp Kutusu ----------

        public async Task<IActionResult> Drafts()
        {
            var email = await CurrentEmailAsync();
            var values = await _context.Messages.AsNoTracking()
                .Include(m => m.Category)
                .Where(m => m.SenderEmail == email && m.IsDraft && !m.IsTrashedBySender)
                .OrderByDescending(m => m.SendDate)
                .ToListAsync();
            return View(values);
        }

        public async Task<IActionResult> Starred()
        {
            var email = await CurrentEmailAsync();
            var values = await _context.Messages.AsNoTracking()
                .Include(m => m.Category)
                .Where(m => m.ReceiverEmail == email && m.IsFavorite && !m.IsDraft && !m.IsTrashedByReceiver)
                .OrderByDescending(m => m.SendDate)
                .ToListAsync();
            return View(values);
        }

        public async Task<IActionResult> Trash()
        {
            var email = await CurrentEmailAsync();
            var values = await _context.Messages.AsNoTracking()
                .Where(m => (m.ReceiverEmail == email && !m.IsDraft && m.IsTrashedByReceiver && !m.IsDeletedByReceiver)
                         || (m.SenderEmail == email && m.IsTrashedBySender && !m.IsDeletedBySender))
                .OrderByDescending(m => m.SendDate)
                .ToListAsync();
            ViewBag.Email = email;
            return View(values);
        }

        // Gönderdiğim mesajı ya da taslağı çöpe at
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TrashOwn(int id, string? back)
        {
            var email = await CurrentEmailAsync();
            var m = await _context.Messages.FirstOrDefaultAsync(x =>
                x.MessageId == id && x.SenderEmail == email && !x.IsTrashedBySender);
            if (m == null) return NotFound();

            m.IsTrashedBySender = true;
            await _context.SaveChangesAsync();
            TempData["Success"] = "Çöp kutusuna taşındı.";
            return RedirectToAction(back == "drafts" ? nameof(Drafts) : nameof(Sendbox));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id)
        {
            var email = await CurrentEmailAsync();
            var m = await _context.Messages.FirstOrDefaultAsync(x =>
                x.MessageId == id && (x.ReceiverEmail == email || x.SenderEmail == email));
            if (m == null) return NotFound();

            if (m.ReceiverEmail == email && !m.IsDeletedByReceiver) m.IsTrashedByReceiver = false;
            if (m.SenderEmail == email && !m.IsDeletedBySender) m.IsTrashedBySender = false;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Mesaj geri alındı.";
            return RedirectToAction(nameof(Trash));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteForever(int id)
        {
            var email = await CurrentEmailAsync();
            var m = await _context.Messages.FirstOrDefaultAsync(x =>
                x.MessageId == id && (x.ReceiverEmail == email || x.SenderEmail == email));
            if (m == null) return NotFound();

            PurgeForUser(m, email);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Mesaj kalıcı olarak silindi.";
            return RedirectToAction(nameof(Trash));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EmptyTrash()
        {
            var email = await CurrentEmailAsync();
            var items = await _context.Messages
                .Where(m => (m.ReceiverEmail == email && !m.IsDraft && m.IsTrashedByReceiver && !m.IsDeletedByReceiver)
                         || (m.SenderEmail == email && m.IsTrashedBySender && !m.IsDeletedBySender))
                .ToListAsync();

            foreach (var m in items) PurgeForUser(m, email);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Çöp kutusu boşaltıldı.";
            return RedirectToAction(nameof(Trash));
        }

        // Yalnızca çöpteki taraf için kalıcı silme; iki taraf da silince (ya da taslaksa) satır kalkar
        private void PurgeForUser(Message m, string email)
        {
            if (m.ReceiverEmail == email && m.IsTrashedByReceiver) m.IsDeletedByReceiver = true;
            if (m.SenderEmail == email && m.IsTrashedBySender) m.IsDeletedBySender = true;

            var senderGone = m.IsDeletedBySender;
            var receiverGone = m.IsDeletedByReceiver || m.IsDraft;
            if (senderGone && receiverGone) _context.Messages.Remove(m);
        }

        // ---------- Yeni mesaj / yanıt / ilet / taslak düzenleme ----------

        [HttpGet]
        public async Task<IActionResult> CreateMessage(int? replyTo, int? forwardOf, int? draftId)
        {
            var email = await CurrentEmailAsync();
            var model = new CreateMessageViewModel();

            if (draftId.HasValue)
            {
                // Sadece kendi taslağını açabilir
                var draft = await _context.Messages.AsNoTracking().FirstOrDefaultAsync(m =>
                    m.MessageId == draftId.Value && m.SenderEmail == email && m.IsDraft && !m.IsTrashedBySender);
                if (draft == null) return NotFound();

                model.MessageId = draft.MessageId;
                model.ParentMessageId = draft.ParentMessageId;
                model.ReceiverEmail = draft.ReceiverEmail;
                model.Subject = draft.Subject;
                model.MessageDetail = new HtmlSanitizer().Sanitize(draft.MessageDetail ?? "");
                model.CategoryId = draft.CategoryId;
            }
            else if (replyTo.HasValue || forwardOf.HasValue)
            {
                var originalId = replyTo ?? forwardOf!.Value;

                // Sadece görme yetkin olan mesajı alıntılayabilirsin
                var original = await _context.Messages.AsNoTracking().FirstOrDefaultAsync(m =>
                    m.MessageId == originalId && !m.IsDraft &&
                    ((m.ReceiverEmail == email && !m.IsTrashedByReceiver) ||
                     (m.SenderEmail == email && !m.IsTrashedBySender)));
                if (original == null) return NotFound();

                model.ParentMessageId = original.MessageId;
                model.CategoryId = original.CategoryId;

                if (replyTo.HasValue)
                {
                    if (original.ReceiverEmail != email) return NotFound();   // yalnızca aldığın mesaja yanıt verilir
                    model.ReceiverEmail = original.SenderEmail;
                    model.Subject = WithPrefix("Re:", original.Subject);
                    model.MessageDetail = BuildReplyQuote(original);
                }
                else
                {
                    model.Subject = WithPrefix("Fwd:", original.Subject);
                    model.MessageDetail = BuildForwardQuote(original);
                }
            }

            await FillComposeViewDataAsync();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateMessageViewModel model, string? submitType)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user?.Email == null) return Forbid();

            var senderEmail = user.Email;                 // gönderen formdan değil, oturumdan
            var isDraft = submitType == "draft";

            model.ReceiverEmail = (model.ReceiverEmail ?? "").Trim();
            model.Subject = (model.Subject ?? "").Trim();
            model.MessageDetail = new HtmlSanitizer().Sanitize(model.MessageDetail ?? "");

            // Kategori geçerli mi (olmayan bir numara gelirse hata vermesin)
            if (model.CategoryId.HasValue &&
                !await _context.Categories.AnyAsync(c => c.CategoryId == model.CategoryId.Value))
            {
                if (!isDraft) ModelState.AddModelError(nameof(model.CategoryId), "Geçersiz kategori.");
                model.CategoryId = null;
            }

            // Yanıtlanan mesaj gerçekten benim mesajım mı
            if (model.ParentMessageId.HasValue)
            {
                var parentId = model.ParentMessageId.Value;
                var ok = await _context.Messages.AnyAsync(m =>
                    m.MessageId == parentId && (m.ReceiverEmail == senderEmail || m.SenderEmail == senderEmail));
                if (!ok) model.ParentMessageId = null;
            }

            if (isDraft)
            {
                // Taslakta alanlar boş olabilir, yalnızca tamamen boş olmasın
                ModelState.Clear();
                if (model.ReceiverEmail.Length == 0 && model.Subject.Length == 0 && IsBlankHtml(model.MessageDetail))
                    ModelState.AddModelError("", "Boş bir taslak kaydedilemez.");
                if (model.Subject.Length > 200)
                    ModelState.AddModelError(nameof(model.Subject), "Konu en fazla 200 karakter olabilir.");
                if (model.ReceiverEmail.Length > 256)
                    ModelState.AddModelError(nameof(model.ReceiverEmail), "E-posta adresi çok uzun.");
            }
            else
            {
                if (IsBlankHtml(model.MessageDetail))
                    ModelState.AddModelError(nameof(model.MessageDetail), "Mesaj içeriği boş olamaz.");
                if (!model.CategoryId.HasValue && ModelState.GetValueOrDefault(nameof(model.CategoryId))?.Errors.Count is null or 0)
                    ModelState.AddModelError(nameof(model.CategoryId), "Lütfen bir kategori seçin.");
            }

            if (!ModelState.IsValid)
            {
                await FillComposeViewDataAsync();
                return View("CreateMessage", model);
            }

            // Mevcut taslağı güncelle ya da yeni kayıt aç
            Message? entity = null;
            if (model.MessageId.HasValue)
            {
                entity = await _context.Messages.FirstOrDefaultAsync(m =>
                    m.MessageId == model.MessageId.Value && m.SenderEmail == senderEmail && m.IsDraft && !m.IsTrashedBySender);
                if (entity == null) return NotFound();
            }
            if (entity == null)
            {
                entity = new Message { SenderEmail = senderEmail };
                _context.Messages.Add(entity);
            }

            entity.ReceiverEmail = model.ReceiverEmail;
            entity.Subject = model.Subject;
            entity.MessageDetail = model.MessageDetail;
            entity.CategoryId = model.CategoryId;
            entity.ParentMessageId = model.ParentMessageId;
            entity.SendDate = DateTime.Now;
            entity.IsDraft = isDraft;
            entity.IsRead = false;
            await _context.SaveChangesAsync();

            if (isDraft)
            {
                TempData["Success"] = "Taslak kaydedildi.";
                return RedirectToAction(nameof(CreateMessage), new { draftId = entity.MessageId });
            }

            // Mesaj artık alıcının Gelen Kutusunda ve bizim Gönderilenlerimizde.
            // Aynı mesajı gerçek e-posta olarak da gönder (hata olursa mesaj yine de kayıtlıdır).
            var receiverIsMember = await _userManager.FindByEmailAsync(entity.ReceiverEmail) != null;
            var mailed = await TrySendEmailAsync(user, entity);

            if (receiverIsMember)
                TempData["Success"] = mailed ? "Mesaj gönderildi." : "Mesaj gönderildi. (E-posta bildirimi iletilemedi.)";
            else if (mailed)
                TempData["Success"] = "Mesaj e-posta adresine gönderildi.";
            else
                TempData["Error"] = "Mesaj kaydedildi ancak e-posta gönderilemedi.";

            return RedirectToAction(nameof(Sendbox));
        }

        // ---------- Yardımcılar ----------

        private async Task FillComposeViewDataAsync()
        {
            var categories = await _context.Categories.AsNoTracking().OrderBy(c => c.CategoryName).ToListAsync();
            ViewBag.Categories = new SelectList(categories, "CategoryId", "CategoryName");

            var user = await _userManager.GetUserAsync(User);
            var full = $"{user?.Name} {user?.Surname}".Trim();
            ViewBag.SenderName = string.IsNullOrWhiteSpace(full) ? user?.UserName : full;
            ViewBag.SenderEmail = user?.Email;
        }
        private async Task<bool> TrySendEmailAsync(AppUser sender, Message message)
        {
            try
            {
                var senderName = $"{sender.Name} {sender.Surname}".Trim();
                if (string.IsNullOrWhiteSpace(senderName)) senderName = sender.UserName ?? sender.Email!;

                var body = message.MessageDetail +
                           "<hr><p style='color:#85899B;font-size:12px'>Bu mesaj Mailora üzerinden " +
                           WebUtility.HtmlEncode(sender.Email) + " adresinden gönderildi. Yanıtınız doğrudan gönderene iletilir.</p>";

                await _emailService.SendAsync(message.ReceiverEmail, message.ReceiverEmail, message.Subject, body,
                                              sender.Email, $"{senderName} (Mailora)");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Mesaj e-postası gönderilemedi: {To}", message.ReceiverEmail);
                return false;
            }
        }

        private static bool IsBlankHtml(string? html)
        {
            var text = WebUtility.HtmlDecode(Regex.Replace(html ?? "", "<[^>]+>", " "));
            return string.IsNullOrWhiteSpace(text);
        }

        private static string WithPrefix(string prefix, string subject) =>
            subject.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? subject : $"{prefix} {subject}";

        private static string BuildReplyQuote(Message original)
        {
            var tr = new CultureInfo("tr-TR");
            var header = WebUtility.HtmlEncode(
                $"{original.SendDate.ToString("d MMMM yyyy HH:mm", tr)} tarihinde {original.SenderEmail} yazdı:");
            var safe = new HtmlSanitizer().Sanitize(original.MessageDetail ?? "");
            return $"<p><br></p><blockquote><p>{header}</p>{safe}</blockquote>";
        }
        private static string BuildForwardQuote(Message original)
        {
            var tr = new CultureInfo("tr-TR");
            string E(string s) => WebUtility.HtmlEncode(s);
            var safe = new HtmlSanitizer().Sanitize(original.MessageDetail ?? "");
            return "<p><br></p><p>---------- İletilen mesaj ----------<br>" +
                   $"Kimden: {E(original.SenderEmail)}<br>" +
                   $"Tarih: {E(original.SendDate.ToString("d MMMM yyyy HH:mm", tr))}<br>" +
                   $"Konu: {E(original.Subject)}<br>" +
                   $"Kime: {E(original.ReceiverEmail)}</p>{safe}";
        }
    }
}