using System;
using System.ComponentModel.DataAnnotations;
using CommuneX.Data;

namespace CommuneX.Models.Direct
{
    public class DirectMessage
    {
        public int Id { get; set; }

        [Required]
        public int ThreadId { get; set; }
        public DirectThread Thread { get; set; } = default!;

        [Required]
        public string UserId { get; set; } = default!;
        public ApplicationUser User { get; set; } = default!;

        [Required]
        [MaxLength(4000)]
        public string Content { get; set; } = string.Empty;

        public bool IsDeleted { get; set; }

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}
