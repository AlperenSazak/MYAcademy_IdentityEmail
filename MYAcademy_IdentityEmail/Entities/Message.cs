namespace MYAcademy_IdentityEmail.Entities
{
    public class Message
    {
        public int MessageId { get; set; }
        public string Subject { get; set; }
        public string MessageDetail { get; set; }
        public string SenderEmail { get; set; }
        public string ReceiverEmail { get; set; }
        public DateTime SendDate { get; set; }
        public bool IsRead { get; set; }
        public bool IsFavorite { get; set; }
        public int? CategoryId { get; set; }
        public Category? Category { get; set; }

        public bool IsDraft { get; set; }             // taslak mı?
        public bool IsTrashedBySender { get; set; }   // gönderen çöpe attı mı?
        public bool IsTrashedByReceiver { get; set; } // alıcı çöpe attı mı?
        public int? ParentMessageId { get; set; }     // yanıt/ilet hangi mesajdan?
        public bool IsDeletedBySender { get; set; }
        public bool IsDeletedByReceiver { get; set; }
    }
}
