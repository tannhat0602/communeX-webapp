using CommuneX.Models.Chat;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using CommuneX.Models.Friends;   // thêm dòng này
using CommuneX.Models.Direct;  // +++
using CommuneX.Models.Notifications;


namespace CommuneX.Data
{
    public class ApplicationUser : IdentityUser
    {
        [StringLength(20, MinimumLength = 3)]
        public string? DisplayName { get; set; }
        public DateTime LastActiveAt { get; set; } = DateTime.UtcNow;
    }

    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Server> Servers { get; set; } = default!;
        public DbSet<Room> Rooms { get; set; } = default!;
        public DbSet<Message> Messages { get; set; } = default!;

        public DbSet<ServerMember> ServerMembers { get; set; } = default!;
        public DbSet<ServerInvite> ServerInvites { get; set; } = default!;

        public DbSet<ServerPlan> ServerPlans { get; set; } = default!;
        public DbSet<ServerSubscription> ServerSubscriptions { get; set; } = default!;
        public DbSet<ServerPayment> ServerPayments { get; set; } = default!;


        public DbSet<FriendRequest> FriendRequests { get; set; } = default!;
        public DbSet<Friendship> Friendships { get; set; } = default!;

        public DbSet<DirectThread> DirectThreads { get; set; } = default!;
        public DbSet<DirectMessage> DirectMessages { get; set; } = default!;

        public DbSet<AppNotification> Notifications { get; set; } = default!;


        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Map Identity user về bảng mặc định
            builder.Entity<ApplicationUser>().ToTable("AspNetUsers");

            // ===== Server =====
            builder.Entity<Server>(e =>
            {
                e.Property(s => s.Name).IsRequired().HasMaxLength(64);

                e.HasMany(s => s.Rooms)
                 .WithOne(r => r.Server)
                 .HasForeignKey(r => r.ServerId)
                 .IsRequired()
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasIndex(s => s.Name);
            });

            // ===== Room =====
            builder.Entity<Room>(e =>
            {
                e.Property(r => r.Name).IsRequired().HasMaxLength(64);
                e.Property(r => r.Type).HasConversion<int>();

                e.HasOne<ApplicationUser>(r => r.Owner)
                 .WithMany()
                 .HasForeignKey(r => r.OwnerId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasIndex(r => new { r.ServerId, r.Type, r.Name }).IsUnique();
                e.HasIndex(r => r.ServerId);
            });

            // ===== Message -> User =====
            builder.Entity<Message>(e =>
            {
                e.HasOne<ApplicationUser>(m => m.User)
                 .WithMany()
                 .HasForeignKey(m => m.UserId)
                 .OnDelete(DeleteBehavior.Cascade)
                 .HasConstraintName("FK_Messages_AspNetUsers_UserId");
            });

            // ===== ServerMember =====
            builder.Entity<ServerMember>(e =>
            {
                e.HasIndex(m => new { m.ServerId, m.UserId }).IsUnique();

                e.HasOne(m => m.Server)
                 .WithMany(s => s.Members)
                 .HasForeignKey(m => m.ServerId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasOne<ApplicationUser>(m => m.User)
                 .WithMany()
                 .HasForeignKey(m => m.UserId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // ===== ServerInvite =====
            builder.Entity<ServerInvite>(e =>
            {
                e.HasIndex(i => i.Code).IsUnique();

                e.HasOne(i => i.Server)
                 .WithMany(s => s.Invites)
                 .HasForeignKey(i => i.ServerId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // ===== ServerPlan =====
            builder.Entity<ServerPlan>(e =>
            {
                e.Property(p => p.Name).IsRequired().HasMaxLength(64);
                e.Property(p => p.Code).HasMaxLength(32);
                e.Property(p => p.Description).HasMaxLength(256);

                // Tiền tệ dạng decimal
                e.Property(p => p.MonthlyPrice)
                    .HasColumnType("decimal(18,2)");
            });

            builder.Entity<ServerPlan>().HasData(
                new ServerPlan
                {
                    Id = 1,
                    Name = "Free",
                    Code = "FREE",
                    Description = "Gói mặc định cho mọi máy chủ",
                    MonthlyPrice = 0m,
                    MaxMembers = 100,
                    MaxTextChannels = 10,
                    MaxVoiceChannels = 5,
                    MaxUploadSizeMb = 8
                },
                new ServerPlan
                {
                    Id = 2,
                    Name = "Boost 1",
                    Code = "BOOST1",
                    Description = "Tăng giới hạn cơ bản cho server",
                    MonthlyPrice = 99000m,
                    MaxMembers = 300,
                    MaxTextChannels = 30,
                    MaxVoiceChannels = 10,
                    MaxUploadSizeMb = 50
                },
                new ServerPlan
                {
                    Id = 3,
                    Name = "Boost 2",
                    Code = "BOOST2",
                    Description = "Giới hạn cao hơn giống server boost",
                    MonthlyPrice = 199000m,
                    MaxMembers = 1000,
                    MaxTextChannels = 100,
                    MaxVoiceChannels = 30,
                    MaxUploadSizeMb = 100
                }
            );


            // ===== ServerSubscription =====
            builder.Entity<ServerSubscription>(e =>
            {
                e.Property(s => s.TotalPrice)
                    .HasColumnType("decimal(18,2)");

                e.HasOne(s => s.Server)
                 .WithMany(sv => sv.Subscriptions)
                 .HasForeignKey(s => s.ServerId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(s => s.Plan)
                 .WithMany(p => p.Subscriptions)
                 .HasForeignKey(s => s.PlanId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(s => s.Owner)
                 .WithMany()
                 .HasForeignKey(s => s.OwnerId)
                 .OnDelete(DeleteBehavior.Restrict);

                // Hỗ trợ query nhanh subscription đang active
                e.HasIndex(s => new { s.ServerId, s.IsActive });
            });

            // ===== ServerPayment =====
            builder.Entity<ServerPayment>(e =>
            {
                e.Property(p => p.Amount)
                    .HasColumnType("decimal(18,2)");

                e.Property(p => p.Currency)
                    .HasMaxLength(8);

                e.Property(p => p.Provider)
                    .HasMaxLength(32);

                e.Property(p => p.ProviderTransactionCode)
                    .HasMaxLength(128);

                e.Property(p => p.CheckoutUrl)
                    .HasMaxLength(512);

                e.HasOne(p => p.Subscription)
                 .WithMany(s => s.Payments)
                 .HasForeignKey(p => p.SubscriptionId)
                 .OnDelete(DeleteBehavior.Cascade);
            });



            // ===== FriendRequest =====
            builder.Entity<FriendRequest>(e =>
            {
                e.HasOne(fr => fr.FromUser)
                 .WithMany()
                 .HasForeignKey(fr => fr.FromUserId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(fr => fr.ToUser)
                 .WithMany()
                 .HasForeignKey(fr => fr.ToUserId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasIndex(fr => new { fr.FromUserId, fr.ToUserId, fr.Status });
            });

            // ===== Friendship =====
            builder.Entity<Friendship>(e =>
            {
                e.HasOne(f => f.User1)
                 .WithMany()
                 .HasForeignKey(f => f.User1Id)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(f => f.User2)
                 .WithMany()
                 .HasForeignKey(f => f.User2Id)
                 .OnDelete(DeleteBehavior.Restrict);

                // Mỗi cặp (User1, User2) chỉ có 1 bản ghi
                e.HasIndex(f => new { f.User1Id, f.User2Id }).IsUnique();
            });


            // ===== Direct DM =====
            builder.Entity<DirectThread>(e =>
            {
                e.HasOne(t => t.User1).WithMany().HasForeignKey(t => t.User1Id)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(t => t.User2).WithMany().HasForeignKey(t => t.User2Id)
                    .OnDelete(DeleteBehavior.Restrict);

                // 1-1 duy nhất cho cặp (User1Id, User2Id)
                e.HasIndex(t => new { t.User1Id, t.User2Id }).IsUnique();
            });

            builder.Entity<DirectMessage>(e =>
            {
                e.HasOne(m => m.Thread).WithMany().HasForeignKey(m => m.ThreadId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasIndex(m => new { m.ThreadId, m.Timestamp });
            });

            builder.Entity<AppNotification>(e =>
            {
                e.HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAt });
                e.HasIndex(x => new { x.UserId, x.GroupKey });
            });

        }
    }
}
