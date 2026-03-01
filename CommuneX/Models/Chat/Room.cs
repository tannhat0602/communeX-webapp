using CommuneX.Data;
using System.ComponentModel.DataAnnotations;

namespace CommuneX.Models.Chat
{
    public class Room
    {
        [Key]
        public int Id { get; set; } // Khóa chính (Primary Key)

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } // Tên phòng chat

        // THUỘC TÍNH MỚI: Khóa ngoại trỏ đến người tạo phòng (Owner)
        public string OwnerId { get; set; }
        public ApplicationUser Owner { get; set; }

        // Thuộc tính điều hướng
        public ICollection<Message> Messages { get; set; } = new List<Message>();
        public int? ServerId { get; set; }
        public Server Server { get; set; } = default!;

        // Loại kênh: Text/Voice
        public ChannelType Type { get; set; } = ChannelType.Text;

        // === MỚI: Lưu thứ tự sắp xếp ===
        public int SortOrder { get; set; } = 0;
    }
}