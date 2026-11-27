using MYAcademy_IdentityEmail.Entities;

namespace MYAcademy_IdentityEmail.Models
{
    public class HeaderViewModel
    {
        public string FullName { get; set; } = string.Empty;
        public string Initials { get; set; } = "?";
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int UnreadCount { get; set; }
        public List<Message> LatestUnread { get; set; } = new();
        public string? ImageUrl { get; set; }
    }
}
