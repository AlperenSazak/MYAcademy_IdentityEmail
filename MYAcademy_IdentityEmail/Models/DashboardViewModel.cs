using MYAcademy_IdentityEmail.Entities;

namespace MYAcademy_IdentityEmail.Models
{
    public class CategoryStat
    {
        public string Name { get; set; } = "";
        public int Count { get; set; }
        public int Percent { get; set; }
    }

    public class DashboardViewModel
    {
        public string FullName { get; set; } = "";
        public int InboxCount { get; set; }
        public int SentCount { get; set; }
        public int UnreadCount { get; set; }
        public int StarredCount { get; set; }
        public int DraftCount { get; set; }
        public List<Message> LatestMessages { get; set; } = new();
        public List<CategoryStat> Categories { get; set; } = new();
    }
}