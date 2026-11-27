using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;
using MYAcademy_IdentityEmail.Services;

namespace MYAcademy_IdentityEmail.Controllers
{
    public class PasswordController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailService _emailService;
        private readonly ILogger<PasswordController> _logger;

        public PasswordController(UserManager<AppUser> userManager, IEmailService emailService,
                                  ILogger<PasswordController> logger)
        {
            _userManager = userManager;
            _emailService = emailService;
            _logger = logger;
        }

        [HttpGet("Login/ForgotPassword")]
        public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

        [HttpPost("Login/ForgotPassword")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user != null && user.EmailConfirmed)
            {
                try
                {
                    var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                    var link = Url.Action("ResetPassword", "Password",
                        new { userId = user.Id, token }, Request.Scheme);

                    var body = $@"<p>Merhaba {user.Name},</p>
                        <p>Şifreni sıfırlamak için aşağıdaki bağlantıya tıkla. Bağlantı <b>30 dakika</b> geçerlidir ve yalnızca bir kez kullanılabilir.</p>
                        <p><a href=""{link}"">Şifremi sıfırla</a></p>
                        <p>Bu isteği sen yapmadıysan bu e-postayı yok sayabilirsin.</p>";

                    await _emailService.SendAsync(user.Email!, user.Name ?? user.Email!, "Mailora · Şifre sıfırlama", body);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Şifre sıfırlama maili gönderilemedi: {Email}", model.Email);
                }
            }

            // Hesap var mı yok mu belli etmeyen, her durumda aynı mesaj
            TempData["Info"] = "Bu adres kayıtlıysa şifre sıfırlama bağlantısı e-postana gönderildi.";
            return RedirectToAction(nameof(ForgotPassword));
        }

        [HttpGet("Login/ResetPassword")]
        public async Task<IActionResult> ResetPassword(string? userId, string? token)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token)) return View("ResetInvalid");

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return View("ResetInvalid");

            var valid = await _userManager.VerifyUserTokenAsync(
                user, _userManager.Options.Tokens.PasswordResetTokenProvider, "ResetPassword", token);
            if (!valid) return View("ResetInvalid");

            return View(new ResetPasswordViewModel { UserId = userId, Token = token });
        }

        [HttpPost("Login/ResetPassword")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByIdAsync(model.UserId);
            if (user == null) return View("ResetInvalid");

            var result = await _userManager.ResetPasswordAsync(user, model.Token, model.NewPassword);
            if (result.Succeeded)
            {
                await _userManager.ResetAccessFailedCountAsync(user);
                TempData["Success"] = "Şifren güncellendi. Yeni şifrenle giriş yapabilirsin.";
                return RedirectToAction("SignIn", "Login");
            }

            if (result.Errors.Any(e => e.Code == "InvalidToken")) return View("ResetInvalid");

            foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
            return View(model);
        }
    }
}