using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmail.Models
{
    public class CreateMessageViewModel
    {
        public int? MessageId { get; set; }          // taslak düzenlerken dolu gelir
        public int? ParentMessageId { get; set; }    // yanıt / ilet ise dolu

        [Required(ErrorMessage = "Alıcı zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
        public string ReceiverEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Konu zorunludur.")]
        [StringLength(200, ErrorMessage = "Konu en fazla 200 karakter olabilir.")]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mesaj içeriği zorunludur.")]
        public string MessageDetail { get; set; } = string.Empty;

        public int? CategoryId { get; set; }
    }
}
