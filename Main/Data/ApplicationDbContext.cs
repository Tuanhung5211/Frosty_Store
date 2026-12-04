using Main.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Main.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Role> Roles { get; set; } = null!;

        public DbSet<User> Users { get; set; } = null!;

        public DbSet<Wallet> Wallets { get; set; } = null!;

        public DbSet<Game> Games { get; set; } = null!;

        public DbSet<Genre> Genres { get; set; } = null!;

        public DbSet<Order> Orders { get; set; } = null!;

        public DbSet<OrderItem> OrderItems { get; set; } = null!;

        public DbSet<GameKey> GameKeys { get; set; } = null!;

        public DbSet<TopUpRequest> TopUpRequests { get; set; } = null!;

public DbSet<Review> Reviews { get; set; } = null!;

        public DbSet<ReviewVote> ReviewVotes { get; set; } = null!;

public DbSet<EventItem> EventItems { get; set; } = null!;

public DbSet<Wishlist> Wishlists { get; set; } = null!;

public DbSet<CartItem> CartItems { get; set; } = null!;

        public DbSet<LibraryItem> LibraryItems { get; set; } = null!;

public DbSet<Notification> Notifications { get; set; } = null!;

public DbSet<SupportTicket> SupportTickets { get; set; } = null!;

        public DbSet<SupportTicketMessage> SupportTicketMessages { get; set; } = null!;

        public DbSet<InGameItem> InGameItems { get; set; } = null!;

        public DbSet<InGameItemSale> InGameItemSales { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            var isSqlite = Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite";

            ConfigureRole(modelBuilder);
            ConfigureUser(modelBuilder, isSqlite);
            ConfigureWallet(modelBuilder);
            ConfigureGame(modelBuilder, isSqlite);
            ConfigureGenre(modelBuilder);
            ConfigureOrder(modelBuilder);
            ConfigureOrderItem(modelBuilder);
            ConfigureGameKey(modelBuilder);
            ConfigureTopUpRequest(modelBuilder);
            ConfigureReview(modelBuilder);
            ConfigureReviewVote(modelBuilder);
            ConfigureEventItem(modelBuilder);
            ConfigureWishlist(modelBuilder);
            ConfigureCartItem(modelBuilder);
            ConfigureLibraryItem(modelBuilder);
            ConfigureNotification(modelBuilder);
            ConfigureSupportTicket(modelBuilder);
            ConfigureSupportTicketMessage(modelBuilder);
            ConfigureInGameItem(modelBuilder);
            ConfigureInGameItemSale(modelBuilder);
        }

        private static void ConfigureRole(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Role>(entity =>
            {
                entity.Property(e => e.Name).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Description).HasMaxLength(500);

                entity.HasIndex(e => e.Name).IsUnique();

                entity.HasMany(e => e.Users)
                      .WithOne(u => u.Role)
                      .HasForeignKey(u => u.RoleId)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }

        private static void ConfigureUser(ModelBuilder modelBuilder, bool isSqlite)
        {
            modelBuilder.Entity<User>(entity =>
            {
                entity.Property(e => e.Username).HasMaxLength(50).IsRequired();
                entity.Property(e => e.PasswordHash).HasMaxLength(500).IsRequired();
                entity.Property(e => e.Email).HasMaxLength(100).IsRequired();
                entity.Property(e => e.FullName).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Country).HasMaxLength(100);
                entity.Property(e => e.JoinedAt).HasDefaultValueSql(isSqlite ? "CURRENT_TIMESTAMP" : "SYSUTCDATETIME()");
                entity.Property(e => e.SecurityStamp).HasMaxLength(64)
                    .HasDefaultValueSql(isSqlite ? "lower(hex(randomblob(16)))" : "NEWID()");
                entity.Property(e => e.WalletBalance)
                      .HasColumnType("decimal(18,2)")
                      .HasDefaultValue(0m);

                entity.HasIndex(e => e.Username).IsUnique();
                entity.HasIndex(e => e.Email).IsUnique();
            });
        }

        private static void ConfigureWallet(ModelBuilder modelBuilder)
        {
            // Quan hệ 1-1: mỗi User có tối đa một Wallet (UserId là unique).
            modelBuilder.Entity<Wallet>(entity =>
            {
                entity.Property(e => e.Balance).HasColumnType("decimal(18,2)");

                entity.HasIndex(e => e.UserId).IsUnique();

                entity.HasOne(e => e.User)
                      .WithOne(u => u.Wallet)
                      .HasForeignKey<Wallet>(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigureGame(ModelBuilder modelBuilder, bool isSqlite)
        {
            modelBuilder.Entity<Game>(entity =>
            {
                entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
                entity.Property(e => e.CoverImagePath).HasMaxLength(500);
                entity.Property(e => e.Status).HasMaxLength(20).IsRequired();

                entity.Property(e => e.FrostyKey).HasMaxLength(64);
                entity.Property(e => e.ListGroup).HasMaxLength(20);
                entity.Property(e => e.Platform).HasMaxLength(50);
                entity.Property(e => e.Developer).HasMaxLength(100);
                entity.Property(e => e.PublisherName).HasMaxLength(100);
                entity.Property(e => e.ReleaseDate).HasMaxLength(40);
                entity.Property(e => e.TrailerUrl).HasMaxLength(500);
                if (!isSqlite)
                {
                    entity.Property(e => e.ScreenshotsJson).HasColumnType("nvarchar(max)");
                    entity.Property(e => e.SystemRequirementsJson).HasColumnType("nvarchar(max)");
                    entity.Property(e => e.CapsuleTagsJson).HasColumnType("nvarchar(max)");
                }
            entity.Property(e => e.SteamReviewCount).HasDefaultValue(0);

                entity.Property(e => e.Price).HasColumnType("decimal(18,2)");
                entity.Property(e => e.SalePrice).HasColumnType("decimal(18,2)");

                entity.HasIndex(e => e.Title);

                // Quan hệ N-N giữa Game và Genre, bảng trung gian: GameGenres.
                entity.HasMany(e => e.Genres)
                      .WithMany(g => g.Games)
                      .UsingEntity(j => j.ToTable("GameGenres"));
            });
        }

        private static void ConfigureGenre(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Genre>(entity =>
            {
                entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Description).HasMaxLength(500);

                entity.HasIndex(e => e.Name).IsUnique();
            });
        }

        private static void ConfigureOrder(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Order>(entity =>
            {
                entity.Property(e => e.OrderCode).HasMaxLength(30).IsRequired();
                entity.Property(e => e.Status).HasMaxLength(20).IsRequired();
                entity.Property(e => e.Note).HasMaxLength(500);
                entity.Property(e => e.CustomerEmail).HasMaxLength(150);
                entity.Property(e => e.GuestToken).HasMaxLength(64);

                entity.Property(e => e.TotalAmount).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PaymentMethod).HasMaxLength(30);
                entity.Property(e => e.WalletAmount).HasColumnType("decimal(18,2)").HasDefaultValue(0m);
                entity.Property(e => e.IdempotencyKey).HasMaxLength(64);
                entity.Property(e => e.RewardPointsAwarded).HasDefaultValue(0);

                entity.HasIndex(e => e.OrderCode).IsUnique();
                entity.HasIndex(e => new { e.UserId, e.IdempotencyKey })
                      .IsUnique()
                      .HasFilter("[IdempotencyKey] IS NOT NULL");

                entity.HasOne(e => e.User)
                      .WithMany(u => u.Orders)
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigureOrderItem(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<OrderItem>(entity =>
            {
                entity.Property(e => e.UnitPrice).HasColumnType("decimal(18,2)");

                entity.HasOne(e => e.Order)
                      .WithMany(o => o.OrderItems)
                      .HasForeignKey(e => e.OrderId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Game)
                      .WithMany(g => g.OrderItems)
                      .HasForeignKey(e => e.GameId)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }

        private static void ConfigureGameKey(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<GameKey>(entity =>
            {
                entity.Property(e => e.Key).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Status).HasMaxLength(20).IsRequired();

                entity.HasIndex(e => e.Key).IsUnique();

                entity.HasOne(e => e.Game)
                      .WithMany(g => g.GameKeys)
                      .HasForeignKey(e => e.GameId)
                      .OnDelete(DeleteBehavior.Restrict);

                // OrderId nullable: key chưa bán thì không thuộc Order nào.
                entity.HasOne(e => e.Order)
                      .WithMany(o => o.GameKeys)
                      .HasForeignKey(e => e.OrderId)
                      .OnDelete(DeleteBehavior.SetNull);
            });
        }

        private static void ConfigureTopUpRequest(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TopUpRequest>(entity =>
            {
                entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Status).HasMaxLength(20).IsRequired();
                entity.Property(e => e.Description).HasMaxLength(500);

                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigureReview(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Review>(entity =>
            {
                entity.Property(e => e.Rating).IsRequired();
                entity.Property(e => e.Content).HasMaxLength(1000);
                entity.Property(e => e.Avatar).HasMaxLength(500);
                entity.Property(e => e.Username).HasMaxLength(100);
                entity.Property(e => e.ReviewCount).HasMaxLength(50);
                entity.Property(e => e.HoursOnRecord).HasMaxLength(50);
                entity.Property(e => e.PostDate).HasMaxLength(50);

                entity.HasIndex(e => new { e.UserId, e.GameId }).IsUnique();

                entity.ToTable(t => t.HasCheckConstraint("CK_Reviews_Rating", "Rating >= 1 AND Rating <= 5"));

                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Game)
                      .WithMany()
                      .HasForeignKey(e => e.GameId)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }

        private static void ConfigureReviewVote(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ReviewVote>(entity =>
            {
                entity.Property(e => e.GuestToken).HasMaxLength(64);

                // Unique theo user đã đăng nhập, và unique theo guest token.
                // Dùng filtered index để nhiều bản ghi NULL không bị coi là trùng.
                entity.HasIndex(e => new { e.ReviewId, e.UserId })
                      .IsUnique()
                      .HasFilter("[UserId] IS NOT NULL");

                entity.HasIndex(e => new { e.ReviewId, e.GuestToken })
                      .IsUnique()
                      .HasFilter("[GuestToken] IS NOT NULL");

                entity.HasOne(e => e.Review)
                      .WithMany()
                      .HasForeignKey(e => e.ReviewId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }

        private static void ConfigureEventItem(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<EventItem>(entity =>
            {
                entity.Property(e => e.Title).HasMaxLength(300).IsRequired();
                entity.Property(e => e.Image).HasMaxLength(500).IsRequired();
                entity.Property(e => e.Date).HasMaxLength(40).IsRequired();
                entity.Property(e => e.Source).HasMaxLength(100).IsRequired();

                entity.HasOne(e => e.Game)
                      .WithMany()
                      .HasForeignKey(e => e.GameId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigureWishlist(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Wishlist>(entity =>
            {
                // Một user chỉ yêu thích một game một lần.
                entity.HasIndex(e => new { e.UserId, e.GameId }).IsUnique();

                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Game)
                      .WithMany()
                      .HasForeignKey(e => e.GameId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigureCartItem(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<CartItem>(entity =>
            {
                // Mỗi user/guest chỉ có một dòng cho mỗi game; số lượng được cộng dồn.
                entity.HasIndex(e => new { e.UserId, e.GameId }).IsUnique();
                entity.Property(e => e.GuestToken).HasMaxLength(64);
                entity.Property(e => e.Quantity).HasDefaultValue(1);
                entity.Property(e => e.UnitPrice).HasColumnType("decimal(18,2)").HasDefaultValue(0m);

                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Game)
                      .WithMany()
                      .HasForeignKey(e => e.GameId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigureLibraryItem(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<LibraryItem>(entity =>
            {
                // Mỗi tài khoản chỉ sở hữu một bản sao của mỗi game.
                entity.HasIndex(e => new { e.UserId, e.GameId }).IsUnique();
                entity.HasIndex(e => e.AcquiredAt);
                entity.Property(e => e.PurchasePrice).HasColumnType("decimal(18,2)");

                // Restrict để tránh nhiều đường cascade (User -> Orders -> ...):
                // muốn xóa tài khoản phải xử lý thư viện trước.
                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Game)
                      .WithMany()
                      .HasForeignKey(e => e.GameId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Order)
                      .WithMany()
                      .HasForeignKey(e => e.OrderId)
                      .OnDelete(DeleteBehavior.SetNull);
            });
        }

        private static void ConfigureNotification(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Notification>(entity =>
            {
                entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
                entity.Property(e => e.Content).HasMaxLength(500).IsRequired();
                entity.Property(e => e.Type).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Link).HasMaxLength(500);

                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigureSupportTicket(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SupportTicket>(entity =>
            {
                entity.Property(e => e.Email).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Subject).HasMaxLength(200).IsRequired();
                entity.Property(e => e.Message).HasMaxLength(2000).IsRequired();
                entity.Property(e => e.Category).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Priority).HasMaxLength(20).IsRequired().HasDefaultValue("Medium");
                entity.Property(e => e.Status).HasMaxLength(20).IsRequired();
                entity.Property(e => e.OrderCode).HasMaxLength(30);
                entity.Property(e => e.AttachmentUrl).HasMaxLength(500);
                entity.Property(e => e.AdminNote).HasMaxLength(1000);

                entity.HasIndex(e => new { e.Status, e.Priority });
                entity.HasIndex(e => e.CreatedAt);

                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.HasMany(e => e.Messages)
                      .WithOne(message => message.SupportTicket)
                      .HasForeignKey(message => message.SupportTicketId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigureSupportTicketMessage(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SupportTicketMessage>(entity =>
            {
                entity.Property(e => e.Content).HasMaxLength(2000).IsRequired();
                entity.HasIndex(e => new { e.SupportTicketId, e.CreatedAt });

                entity.HasOne(e => e.SenderUser)
                      .WithMany()
                      .HasForeignKey(e => e.SenderUserId)
                      .OnDelete(DeleteBehavior.SetNull);
            });
        }

        private static void ConfigureInGameItem(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<InGameItem>(entity =>
            {
                entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
                entity.Property(e => e.ItemType).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Rarity).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Price).HasColumnType("decimal(18,2)");

                entity.HasIndex(e => new { e.GameId, e.ItemType });

                entity.HasOne(e => e.Game)
                      .WithMany()
                      .HasForeignKey(e => e.GameId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigureInGameItemSale(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<InGameItemSale>(entity =>
            {
                entity.Property(e => e.OrderCode).HasMaxLength(50).IsRequired();
                entity.Property(e => e.UnitPrice).HasColumnType("decimal(18,2)");
                entity.Property(e => e.TotalAmount).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PaymentMethod).HasMaxLength(30).IsRequired();
                entity.Property(e => e.Status).HasMaxLength(30).IsRequired();

                entity.HasIndex(e => e.SoldAt);
                entity.HasIndex(e => new { e.Status, e.SoldAt });
                entity.HasIndex(e => e.InGameItemId);

                entity.HasOne(e => e.InGameItem)
                      .WithMany(item => item.Sales)
                      .HasForeignKey(e => e.InGameItemId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}
