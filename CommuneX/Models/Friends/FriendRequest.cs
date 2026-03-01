using System;
using System.ComponentModel.DataAnnotations;
using CommuneX.Data;

namespace CommuneX.Models.Friends
{
    public enum FriendRequestStatus
    {
        Pending = 0,
        Accepted = 1,
        Declined = 2,
        Blocked = 3
    }

    public class FriendRequest
    {
        public int Id { get; set; }

        [Required]
        public string FromUserId { get; set; } = default!;
        public ApplicationUser FromUser { get; set; } = default!;

        [Required]
        public string ToUserId { get; set; } = default!;
        public ApplicationUser ToUser { get; set; } = default!;

        public FriendRequestStatus Status { get; set; } = FriendRequestStatus.Pending;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? RespondedAt { get; set; }
    }
}
