namespace CommuneX.Models.Notifications
{
    public class NotificationDto
    {
        public long id { get; set; }
        public int type { get; set; }
        public string title { get; set; } = "";
        public string? body { get; set; }
        public string? url { get; set; }
        public string createdAtIso { get; set; } = "";
        public bool isRead { get; set; }
        public string? actorUserId { get; set; }
    }
}
