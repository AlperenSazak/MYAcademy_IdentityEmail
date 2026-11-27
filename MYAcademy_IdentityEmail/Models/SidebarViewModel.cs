using MYAcademy_IdentityEmail.Entities;

namespace MYAcademy_IdentityEmail.Models
{
    public class SidebarViewModel
    {
        public int UnreadCount { get; set; }
        public int DraftCount { get; set; }
        public int StarredCount { get; set; }
        public int TrashCount { get; set; }
        public List<Category> Categories { get; set; } = new();
    }
}
