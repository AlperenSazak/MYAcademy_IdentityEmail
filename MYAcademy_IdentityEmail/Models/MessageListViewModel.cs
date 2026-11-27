using MYAcademy_IdentityEmail.Entities;

namespace MYAcademy_IdentityEmail.Models
{
    public class MessageListViewModel
    {
        public List<Message> Messages { get; set; } = new();

        // Filtre / arama / sıralama durumu (sayfa yenilenince kaybolmasın)
        public string? Search { get; set; }
        public int? CategoryId { get; set; }
        public string Sort { get; set; } = "newest";   // newest | oldest

        // Sidebar rozetleri
        public int UnreadCount { get; set; }
    }
}
