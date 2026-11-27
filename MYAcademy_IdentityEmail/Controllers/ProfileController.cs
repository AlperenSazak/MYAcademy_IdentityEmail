using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;

namespace MYAcademy_IdentityEmail.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private static readonly string[] AllowedExt = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxBytes = 2 * 1024 * 1024;   // 2 MB

        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IWebHostEnvironment _env;

        public ProfileController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager,
                                 IWebHostEnvironment env)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _env = env;
        }

        // ---------- Profil ----------

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            return View(ToModel(user));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            // Gösterim alanları formdan alınmaz
            model.Email = user.Email;
            model.UserName = user.UserName;
            model.ImageUrl = user.ImageUrl;

            string? newImageUrl = null;
            if (model.ImageFile is { Length: > 0 })
            {
                var ext = Path.GetExtension(model.ImageFile.FileName).ToLowerInvariant();
                if (!AllowedExt.Contains(ext) || !model.ImageFile.ContentType.StartsWith("image/"))
                    ModelState.AddModelError(nameof(model.ImageFile), "Yalnızca JPG, PNG veya WEBP yükleyebilirsin.");
                else if (model.ImageFile.Length > MaxBytes)
                    ModelState.AddModelError(nameof(model.ImageFile), "Fotoğraf en fazla 2 MB olabilir.");
                else
                {
                    var dir = Path.Combine(_env.WebRootPath, "uploads", "profiles");
                    Directory.CreateDirectory(dir);

                    var fileName = $"{Guid.NewGuid():N}{ext}";   // kullanıcının dosya adı kullanılmaz
                    await using (var fs = new FileStream(Path.Combine(dir, fileName), FileMode.Create))
                        await model.ImageFile.CopyToAsync(fs);

                    newImageUrl = $"/uploads/profiles/{fileName}";
                }
            }

            if (!ModelState.IsValid) return View(model);

            user.Name = model.Name.Trim();
            user.Surname = model.Surname.Trim();
            user.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();

            var oldImage = user.ImageUrl;
            if (newImageUrl != null) user.ImageUrl = newImageUrl;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
                return View(model);
            }

            // Eski fotoğrafı diskten temizle
            if (newImageUrl != null && !string.IsNullOrEmpty(oldImage) && oldImage.StartsWith("/uploads/profiles/"))
            {
                var oldPath = Path.Combine(_env.WebRootPath, oldImage.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
            }

            TempData["Success"] = "Profilin güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- Ayarlar (şifre değiştir) ----------

        [HttpGet]
        public IActionResult Settings() => View(new ChangePasswordViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Settings(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var e in result.Errors)
                    ModelState.AddModelError("", e.Code == "PasswordMismatch" ? "Mevcut şifre hatalı." : e.Description);
                return View(new ChangePasswordViewModel());
            }

            await _signInManager.RefreshSignInAsync(user);   // oturum açık kalsın
            TempData["Success"] = "Şifren değiştirildi.";
            return RedirectToAction(nameof(Settings));
        }

        private static ProfileViewModel ToModel(AppUser u) => new()
        {
            Name = u.Name ?? "",
            Surname = u.Surname ?? "",
            Description = u.Description,
            ImageUrl = u.ImageUrl,
            Email = u.Email,
            UserName = u.UserName
        };
    }
}