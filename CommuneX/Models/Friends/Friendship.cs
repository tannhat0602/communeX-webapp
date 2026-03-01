using System;
using System.ComponentModel.DataAnnotations;
using CommuneX.Data;

namespace CommuneX.Models.Friends
{
    public class Friendship
    {
        public int Id { get; set; }

        [Required]
        public string User1Id { get; set; } = default!;
        public ApplicationUser User1 { get; set; } = default!;

        [Required]
        public string User2Id { get; set; } = default!;
        public ApplicationUser User2 { get; set; } = default!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
