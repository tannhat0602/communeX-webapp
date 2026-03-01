namespace CommuneX.Models
{
    public class UserTrayViewModel
    {
        public string UserName { get; set; } = "Nhật Tân";
        public string? AvatarUrl { get; set; } // null -> dùng chữ cái đầu
        public string Status { get; set; } = "online"; // online|idle|dnd|offline
        public bool IsMuted { get; set; }
        public bool IsDeafened { get; set; }
    }
}
