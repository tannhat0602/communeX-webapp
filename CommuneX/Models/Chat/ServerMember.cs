using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CommuneX.Data;

namespace CommuneX.Models.Chat
{
    public enum ServerRole { Member = 0, Moderator = 1, Owner = 2 }

    public class ServerMember
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ServerId { get; set; }
        [ForeignKey(nameof(ServerId))]
        public Server? Server { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        [ForeignKey(nameof(UserId))]
        public ApplicationUser? User { get; set; }

        [Required]
        public ServerRole Role { get; set; } = ServerRole.Member;

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    }
}
