using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmail.Models
{
    public class VerifyCodeViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğrulama kodu zorunludur.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Kod 6 haneli olmalıdır.")]
        public string Code { get; set; } = string.Empty;

        public int RemainingSeconds { get; set; }   // YENİ: kodun kalan geçerlilik süresi
    }
}
