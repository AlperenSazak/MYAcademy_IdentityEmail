using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;
using MYAcademy_IdentityEmail.Services;
using Microsoft.Extensions.Logging;

namespace MYAcademy_IdentityEmail.Controllers
{
    public class RegisterController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailService _emailService;      // YENİ: mail servisi
        private readonly ILogger<RegisterController> _logger;

        public RegisterController(UserManager<AppUser> userManager, IEmailService emailService, ILogger<RegisterController> logger)
        {
            _userManager = userManager;
            _emailService = emailService;
            _logger = logger;
        }

        public IActionResult SignUp()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SignUp(UserRegisterViewModel model)
        {
            // YENİ: form kurallarını (zorunlu alan, şifre eşleşmesi) kontrol et
            if (!ModelState.IsValid)
                return View(model);

            AppUser appUser = new AppUser()
            {
                Name = model.Name,
                Surname = model.Surname,
                UserName = model.Username,
                Email = model.Email
            };
            SetNewCode(appUser);                            // YENİ: kod + 10 dk süre

            var result = await _userManager.CreateAsync(appUser, model.Password);

            if (!result.Succeeded)
            {
                // YENİ: Identity hatalarını (şifre kısa, e-posta kayıtlı vs.) ekranda göster
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);
                return View(model);
            }

            // ESKİ: 15 satırlık SMTP kodu burada duruyordu, artık tek satır
            if (await TrySendCodeAsync(appUser))
                TempData["Success"] = "Doğrulama kodu e-posta adresinize gönderildi.";
            else
                TempData["Error"] = "Doğrulama maili gönderilemedi. Aşağıdan tekrar gönderebilirsiniz.";

            // ESKİ: Login'e yönlendiriyordu. Şimdi kod giriş sayfasına gidiyor.
            return RedirectToAction("VerifyCode", new { email = appUser.Email });
        }

        [HttpGet]
        public async Task<IActionResult> VerifyCode(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return RedirectToAction("SignUp");

            var user = await _userManager.FindByEmailAsync(email);

            if (user != null && user.EmailConfirmed)
                return RedirectToAction("SignIn", "Login");

            // Kodun kalan süresi (saniye). Kullanıcı yoksa da aynı sayfayı göster, hesap var mı belli olmasın.
            int remaining = 0;
            if (user?.ValidCodeExpiry != null)
                remaining = Math.Max(0, (int)(user.ValidCodeExpiry.Value - DateTime.UtcNow).TotalSeconds);

            return View(new VerifyCodeViewModel { Email = email, RemainingSeconds = remaining });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyCode(VerifyCodeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Lütfen 6 haneli kodu eksiksiz girin.";
                return RedirectToAction("VerifyCode", new { email = model.Email });
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                TempData["Error"] = "Kod geçersiz veya süresi dolmuş.";
                return RedirectToAction("VerifyCode", new { email = model.Email });
            }

            if (user.EmailConfirmed)
                return RedirectToAction("SignIn", "Login");

            if (await _userManager.IsLockedOutAsync(user))
            {
                TempData["Error"] = "Çok fazla hatalı deneme. Lütfen birkaç dakika sonra tekrar deneyin.";
                return RedirectToAction("VerifyCode", new { email = model.Email });
            }

            if (user.ValidCode == null || user.ValidCodeExpiry == null || user.ValidCodeExpiry < DateTime.UtcNow)
            {
                TempData["Error"] = "Kodun süresi doldu. Lütfen yeni bir kod isteyin.";
                return RedirectToAction("VerifyCode", new { email = model.Email });
            }

            if (user.ValidCode.ToString() != model.Code)
            {
                await _userManager.AccessFailedAsync(user);   // 5 yanlışta hesap kilitlenir
                TempData["Error"] = "Girdiğiniz kod hatalı. Lütfen tekrar deneyin.";
                return RedirectToAction("VerifyCode", new { email = model.Email });
            }

            // Kod doğru: hesabı onayla, kodu sil (tek kullanımlık)
            user.EmailConfirmed = true;
            user.ValidCode = null;
            user.ValidCodeExpiry = null;
            await _userManager.UpdateAsync(user);
            await _userManager.ResetAccessFailedCountAsync(user);

            TempData["Success"] = "E-posta adresiniz doğrulandı. Giriş yapabilirsiniz.";
            return RedirectToAction("SignIn", "Login");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendCode(string email)
        {
            var user = await _userManager.FindByEmailAsync(email);

            if (user != null && !user.EmailConfirmed)
            {
                // Son kod 1 dakikadan kısa süre önce gönderildiyse bekle
                if (user.ValidCodeExpiry > DateTime.UtcNow.AddMinutes(9))
                {
                    TempData["Error"] = "Lütfen yeni kod istemeden önce 1 dakika bekleyin.";
                    return RedirectToAction("VerifyCode", new { email });
                }

                SetNewCode(user);
                await _userManager.UpdateAsync(user);
                await TrySendCodeAsync(user);
            }

            // Hesap var mı yok mu belli etmemek için hep aynı mesaj
            TempData["Success"] = "Hesabınız varsa yeni kod e-posta adresinize gönderildi.";
            return RedirectToAction("VerifyCode", new { email });
        }

        // Kod üret ve 10 dakikalık süre ver.
        // Random yerine RandomNumberGenerator: tahmin edilmesi çok daha zor.
        private static void SetNewCode(AppUser user)
        {
            user.ValidCode = RandomNumberGenerator.GetInt32(100000, 1000000);
            user.ValidCodeExpiry = DateTime.UtcNow.AddMinutes(10);
        }

        // Maili gönder. Mail giderken hata olursa sayfa patlamasın, true/false dönsün.
        private async Task<bool> TrySendCodeAsync(AppUser user)
        {
            try
            {
                var body = $"<p>Merhaba {System.Net.WebUtility.HtmlEncode(user.Name)},</p>" +
                           $"<p>Doğrulama kodunuz: <strong style='font-size:22px'>{user.ValidCode}</strong></p>" +
                           "<p>Kod 10 dakika geçerlidir.</p>";

                await _emailService.SendAsync(user.Email!, user.Name ?? "Kullanıcı",
                                              "Mailora - E-posta Doğrulama Kodu", body);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Doğrulama maili gönderilemedi: {Email}", user.Email);
                return false;
            }
        }
    }
}