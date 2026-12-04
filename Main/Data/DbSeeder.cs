using FrostyStore.Models;
using Main.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text.Json;

namespace Main.Data
{
    public static class DbSeeder
    {
        private const string DefaultPassword = "123456";

        public static async Task SeedAsync(ApplicationDbContext context)
        {
            // Idempotent: dữ liệu gốc (roles/users/genres) chỉ seed 1 lần.
            if (!await context.Roles.AnyAsync())
            {
                await SeedBaseDataAsync(context);
            }

            // Chỉ giữ game thật lấy từ Steam Store.
            await SeedSteamSamplesAsync(context);

            // 10 review thật lấy từ Steam Community cho từng game mẫu.
            await SeedSteamReviewsAsync(context);

            // Số liệu bán game thực tế từ 2022 đến hiện tại cho Dashboard & Báo cáo doanh thu.
            await SeedHistoricalSalesAsync(context);

            // Dữ liệu vật phẩm trong game & lịch sử bán hàng từ 2022 đến hiện tại cho Dashboard Vật phẩm.
            await SeedInGameItemSalesAsync(context);
        }

        private static async Task SeedBaseDataAsync(ApplicationDbContext context)
        {
            var hasher = new PasswordHasher<User>();

            // ---------- 1. Roles ----------
            var adminRole = new Role { Name = "Admin", Description = "Quản trị viên hệ thống" };
            var playerRole = new Role { Name = "Player", Description = "Người chơi" };

            context.Roles.AddRange(adminRole, playerRole);
            await context.SaveChangesAsync();

            // ---------- 2. Users + Wallets ----------
            var admin = CreateUser(hasher, "admin", "admin@pipe.com", "Quản trị viên", adminRole);
            admin.Wallet = new Wallet { Balance = 0m };
            admin.WalletBalance = admin.Wallet.Balance;

            var player1 = CreateUser(hasher, "player1", "player1@pipe.com", "Người chơi 1", playerRole);
            player1.Wallet = new Wallet { Balance = 500_000m };
            player1.WalletBalance = player1.Wallet.Balance;

            var player2 = CreateUser(hasher, "player2", "player2@pipe.com", "Người chơi 2", playerRole);
            player2.Wallet = new Wallet { Balance = 200_000m };
            player2.WalletBalance = player2.Wallet.Balance;

            context.Users.AddRange(admin, player1, player2);
            await context.SaveChangesAsync();

            // ---------- 3. Genres ----------
            var action = new Genre { Name = "Hành động", Description = "Trò chơi hành động, nhịp độ nhanh" };
            var rpg = new Genre { Name = "Nhập vai", Description = "Trò chơi nhập vai, cốt truyện sâu" };
            var fantasy = new Genre { Name = "Giả tưởng", Description = "Thế giới giả tưởng, phép thuật" };

            context.Genres.AddRange(action, rpg, fantasy);
            await context.SaveChangesAsync();
        }

        /// <summary>
        /// 5 game mẫu bổ sung để thử phân trang Store (11 game / 6 mỗi trang = 2 trang).
        /// Idempotent theo Title, chạy được cả trên DB đã seed từ trước.
        /// </summary>
        private static async Task SeedExtraGamesAsync(ApplicationDbContext context)
        {
            var extras = new (string Title, string Description, string Cover, decimal Price, string[] Genres)[]
            {
                ("Neon Strike", "Bắn súng góc nhìn thứ nhất trong đô thị tương lai.",
                    "/images/games/cyber-racer.jpg", 180_000m, new[] { "Hành động" }),
                ("Mystic Legends", "Hành trình nhập vai giữa các bộ tộc cổ đại.",
                    "/images/games/dungeon-master.jpg", 350_000m, new[] { "Nhập vai" }),
                ("Dragon Realm", "Thuần phục rồng và giải cứu vương quốc.",
                    "/images/games/sky-adventure.jpg", 220_000m, new[] { "Giả tưởng" }),
                ("Shadow Protocol", "Nhiệm vụ hành động bí mật, nhịp độ nhanh.",
                    "/images/games/pixel-warrior.jpg", 120_000m, new[] { "Hành động" }),
                ("Frost Kingdom", "Nhập vai sinh tồn nơi vương quốc băng giá.",
                    "/images/games/kingdom-builder.jpg", 280_000m, new[] { "Nhập vai", "Giả tưởng" })
            };

            var existingTitles = await context.Games
                .Select(g => g.Title)
                .ToListAsync();

            var genres = await context.Genres.ToListAsync();
            var publisherId = await context.Users
                .Where(u => u.Username == "admin")
                .Select(u => u.Id)
                .FirstOrDefaultAsync();

            foreach (var extra in extras)
            {
                if (existingTitles.Contains(extra.Title))
                {
                    continue;
                }

                context.Games.Add(new Game
                {
                    Title = extra.Title,
                    Description = extra.Description,
                    CoverImagePath = extra.Cover,
                    Price = extra.Price,
                    Status = "Approved",
                    IsDeleted = false,
                    PublisherId = publisherId,
                    Genres = genres.Where(g => extra.Genres.Contains(g.Name)).ToList()
                });
            }

            await context.SaveChangesAsync();
        }

        /// <summary>
        /// 11 tựa game Frosty Store với đầy đủ metadata (screenshots, tags, cấu hình, trailer).
        /// Idempotent theo Title. Dữ liệu này là nguồn duy nhất cho HomeController.Frosty.
        /// </summary>
        private static async Task SeedFrostyGamesAsync(ApplicationDbContext context)
        {
            var items = new (string Key, string Title, string Desc, string Cover, decimal Price,
                             decimal Sale, int Discount, string[] Tags, string Category,
                             bool Spotlight, bool Offer, string Group, string Platform)[]
            {
                ("frostbound", "Frostbound: Winter's Edge", "Khám phá vùng đất đóng băng, săn di tích cổ đại và cứu thế giới khỏi mùa đông vĩnh cửu.", "https://images.unsplash.com/photo-1519681393784-d120267933ba?auto=format&fit=crop&w=1400&q=80", 790000m, 158000m, 80, new[]{"Action","Open World","RPG"}, "Action", true, true, "hot", "PC / Console"),
                ("snowfall-chronicles", "Snowfall Chronicles", "Hành trình của những người anh hùng trong cơn bão tuyết cuối cùng của vương quốc.", "https://images.unsplash.com/photo-1483347756197-71ef80e95f73?auto=format&fit=crop&w=1400&q=80", 1185000m, 237000m, 80, new[]{"Adventure","Story Rich","Single Player"}, "Adventure", true, false, "new", "PC"),
                ("frosty-arena", "Frosty Arena", "Đấu trường băng giá 5v5, lên rank và giành trang phục Giáng Sinh độc quyền.", "https://images.unsplash.com/photo-1512909006721-3d6018887383?auto=format&fit=crop&w=1400&q=80", 0m, 0m, 0, new[]{"MOBA","Competitive","Free to Play"}, "Strategy", true, false, "hot", "PC"),
                ("winter-jest", "Winter Jest", "Trò đùa băng giá và những pha nhầm lẫn Noel hài hước.", "https://picsum.photos/seed/noel1/600/340", 790000m, 197500m, 75, new[]{"Indie","Comedy"}, "Indie", false, true, "sale", "PC"),
                ("crystal-quest", "Crystal Quest", "Giải các câu đố pha lê trong hang động băng giá.", "https://picsum.photos/seed/noel2/600/340", 650000m, 162500m, 75, new[]{"Puzzle","Family"}, "Indie", false, true, "sale", "PC"),
                ("santa-workshop", "Santa's Workshop", "Quản lý xưởng sản xuất quà Noel của ông già Noel.", "https://picsum.photos/seed/noel3/600/340", 490000m, 147000m, 70, new[]{"Simulation","Family"}, "Family", false, true, "new", "PC"),
                ("icebreaker", "Icebreaker Tactics", "Chiến thuật phá băng trong các trận đấu turn-based.", "https://picsum.photos/seed/noel4/600/340", 890000m, 267000m, 70, new[]{"Strategy","Turn-based"}, "Strategy", false, true, "hot", "PC / Console"),
                ("polar-express", "Polar Express", "Chuyến tàu băng giá đến vùng cực quang.", "https://picsum.photos/seed/noel5/600/340", 390000m, 117000m, 70, new[]{"Adventure","Family"}, "Family", false, true, "new", "PC"),
                ("aurora-legends", "Aurora Legends", "Huyền thoại ánh sáng bắc cực trong thế giới mở.", "https://picsum.photos/seed/noel6/600/340", 720000m, 216000m, 70, new[]{"RPG","Open World"}, "Action", false, true, "new", "PC"),
                ("snowbound", "Snowbound", "Sinh tồn trong cơn bão tuyết và những điều bí ẩn.", "https://picsum.photos/seed/noel7/600/340", 550000m, 165000m, 70, new[]{"Horror","Survival"}, "Horror", false, true, "sale", "PC"),
                ("merry-brawlers", "Merry Brawlers", "Đấu trường party brawler đậm chất Noel.", "https://picsum.photos/seed/noel8/600/340", 330000m, 99000m, 70, new[]{"Fighting","Party"}, "Action", false, true, "sale", "PC")
            };

            var existing = await context.Games.Select(g => g.Title).ToListAsync();
            var publisherId = await context.Users
                .Where(u => u.Username == "admin")
                .Select(u => u.Id)
                .FirstOrDefaultAsync();

            var requirements = new
            {
                Minimum = new { OS = "Windows 10 64-bit", Processor = "Intel Core i5-7700K / Ryzen 5 1600", Memory = "16 GB RAM", Graphics = "GTX 1060 6GB / RX 480 8GB", DirectX = "Version 12", Storage = "130 GB available space" },
                Recommended = new { OS = "Windows 11 64-bit", Processor = "Intel Core i7-10700 / Ryzen 7 3700X", Memory = "32 GB RAM", Graphics = "RTX 2070 SUPER / RX 6700 XT / ARC A750", DirectX = "Version 12", Storage = "200 GB available space" }
            };
            string requirementsJson = JsonSerializer.Serialize(requirements);

            foreach (var item in items)
            {
                var shots = Enumerable.Range(1, 8)
                    .Select(i => $"https://picsum.photos/seed/{item.Key}{i}/900/506")
                    .ToList();

                // Upsert: game có thể đã được tạo tự động bởi DatHang ở các phiên trước.
                var game = await context.Games.FirstOrDefaultAsync(g => g.Title == item.Title);
                if (game is null)
                {
                    game = new Game { Title = item.Title, PublisherId = publisherId };
                    context.Games.Add(game);
                }

                game.Description = item.Desc;
                game.CoverImagePath = item.Cover;
                game.Price = item.Price == 0m ? item.Sale : item.Price;
                game.SalePrice = item.Sale == 0m ? null : item.Sale;
                game.DiscountPercent = item.Discount;
                game.Status = "Approved";
                game.IsDeleted = false;
                game.IsFrosty = true;
                game.FrostyKey = item.Key;
                game.IsSpotlight = item.Spotlight;
                game.IsSpecialOffer = item.Offer;
                // Giữ demo sale luôn hiệu lực (không có khung giờ giới hạn).
                game.IsOnSale = item.Sale > 0 && item.Discount > 0;
                game.SaleStartDate = null;
                game.SaleEndDate = null;
                game.ListGroup = item.Group;
                game.Platform = item.Platform;
                game.Developer = "Everstone Studio";
                game.PublisherName = "Northwind Interactive";
                game.ReleaseDate = "15 Nov, 2026";
                game.TrailerUrl = "https://www.youtube.com/embed/ScMzIvxBSi4";
                game.ScreenshotsJson = JsonSerializer.Serialize(shots);
                game.SystemRequirementsJson = requirementsJson;
                game.CapsuleTagsJson = JsonSerializer.Serialize(item.Tags);
            }

            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Nạp 6 game thật lấy từ Steam Store (snapshot JSON nhúng trong assembly).
        /// Chỉ dùng cho mục đích học tập, idempotent theo Title.
        /// </summary>
        private static async Task SeedSteamSamplesAsync(ApplicationDbContext context)
        {
            var assembly = typeof(DbSeeder).Assembly;
            var resourceName = assembly.GetManifestResourceNames()
                .FirstOrDefault(name => name.EndsWith("steam-samples.json", StringComparison.OrdinalIgnoreCase));

            if (resourceName is null)
                return;

            await using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is null)
                return;

            var samples = await JsonSerializer.DeserializeAsync<List<SteamSampleSeed>>(
                stream,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (samples is null || samples.Count == 0)
                return;

            var publisherId = await context.Users
                .Where(u => u.Username == "admin")
                .Select(u => u.Id)
                .FirstOrDefaultAsync();

            foreach (var sample in samples)
            {
                var game = await context.Games.FirstOrDefaultAsync(g => g.Title == sample.Title);

                if (game is null)
                {
                    game = new Game { Title = sample.Title, PublisherId = publisherId };
                    context.Games.Add(game);
                }

                game.Description = sample.ShortDescription + "<!--ABOUT-->" + sample.About;
                game.CoverImagePath = sample.Cover;
                game.Price = sample.Price;
                game.SalePrice = sample.SalePrice;
                game.DiscountPercent = sample.DiscountPercent;
                game.IsOnSale = sample.SalePrice.HasValue && sample.DiscountPercent > 0;
                game.SaleStartDate = null;
                game.SaleEndDate = null;
                game.Status = "Approved";
                game.IsDeleted = false;
                game.IsFrosty = true;
                game.FrostyKey = sample.Key;
                game.IsSpotlight = false;
                game.IsSpecialOffer = sample.DiscountPercent > 0;
                game.ListGroup = sample.Group;
                game.Platform = sample.Platform;
                game.Developer = sample.Developer;
                game.PublisherName = sample.Publisher;
                game.ReleaseDate = sample.ReleaseDate;
                game.TrailerUrl = sample.Trailer;
                game.ScreenshotsJson = JsonSerializer.Serialize(sample.Screenshots);
                game.SystemRequirementsJson = JsonSerializer.Serialize(sample.Requirements);
                game.CapsuleTagsJson = JsonSerializer.Serialize(sample.Tags);
                game.SteamReviewCount = sample.SteamReviewCount;
            }

            await context.SaveChangesAsync();
        }

        private sealed class SteamSampleSeed
        {
            public int AppId { get; set; }
            public string Key { get; set; } = string.Empty;
            public string Title { get; set; } = string.Empty;
            public string ShortDescription { get; set; } = string.Empty;
            public string About { get; set; } = string.Empty;
            public decimal Price { get; set; }
            public decimal? SalePrice { get; set; }
            public int DiscountPercent { get; set; }
            public List<string> Tags { get; set; } = new();
            public string Developer { get; set; } = string.Empty;
            public string Publisher { get; set; } = string.Empty;
            public string ReleaseDate { get; set; } = string.Empty;
            public string Cover { get; set; } = string.Empty;
            public string? Trailer { get; set; }
            public List<string> Screenshots { get; set; } = new();
            public string Group { get; set; } = string.Empty;
            public string Platform { get; set; } = string.Empty;
            public int SteamReviewCount { get; set; }
            public Dictionary<string, SystemRequirements> Requirements { get; set; } = new();
        }

        /// <summary>
        /// 10 review thật lấy từ Steam Community cho từng game mẫu (<c>steam-*</c>).
        /// Idempotent theo cặp (UserId, GameId); không ghi đè lượt vote đã cộng dồn.
        /// </summary>
        private static async Task SeedSteamReviewsAsync(ApplicationDbContext context)
        {
            var assembly = typeof(DbSeeder).Assembly;
            var resourceName = assembly.GetManifestResourceNames()
                .FirstOrDefault(name => name.EndsWith("steam-reviews.json", StringComparison.OrdinalIgnoreCase));

            if (resourceName is null)
                return;

            await using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is null)
                return;

            var samples = await JsonSerializer.DeserializeAsync<List<SteamReviewSeedFile>>(
                stream,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (samples is null || samples.Count == 0)
                return;

            var playerRoleId = await context.Roles
                .Where(r => r.Name == "Player")
                .Select(r => r.Id)
                .FirstAsync();

            // 20 user ảo đóng vai người đánh giá (batch load 1 query).
            var hasher = new PasswordHasher<User>();
            var reviewerUsernames = Enumerable.Range(1, 20).Select(i => $"steam_reviewer_{i:00}").ToList();
            var existingReviewers = await context.Users
                .Where(u => reviewerUsernames.Contains(u.Username))
                .ToDictionaryAsync(u => u.Username);

            var addedReviewers = new List<User>();
            var reviewerList = new List<User>(20);
            for (var i = 1; i <= 20; i++)
            {
                var username = reviewerUsernames[i - 1];
                if (!existingReviewers.TryGetValue(username, out var reviewer))
                {
                    reviewer = new User
                    {
                        Username = username,
                        Email = $"{username}@frosty.local",
                        FullName = $"Steam Reviewer {i:00}",
                        Country = "Steam",
                        JoinedAt = DateTime.UtcNow,
                        SecurityStamp = Guid.NewGuid().ToString("N"),
                        IsActive = false,
                        WalletBalance = 0m,
                        RoleId = playerRoleId
                    };
                    reviewer.PasswordHash = hasher.HashPassword(reviewer, Guid.NewGuid().ToString("N"));
                    context.Users.Add(reviewer);
                    addedReviewers.Add(reviewer);
                }
                reviewerList.Add(reviewer);
            }
            if (addedReviewers.Count > 0)
            {
                await context.SaveChangesAsync();
            }
            var reviewerIds = reviewerList.Select(u => u.Id).ToList();

            // Batch load Games theo FrostyKey (1 query).
            var sampleKeys = samples.Select(s => s.Key).Where(k => !string.IsNullOrWhiteSpace(k)).Distinct().ToList();
            var gamesByKey = (await context.Games
                    .Where(g => g.FrostyKey != null && sampleKeys.Contains(g.FrostyKey))
                    .ToListAsync())
                .ToDictionary(g => g.FrostyKey!);

            var targetGameIds = gamesByKey.Values.Select(g => g.Id).ToList();
            if (targetGameIds.Count == 0)
            {
                return;
            }

            // Xóa 1 lần các review generic cũ do SeedFrostyReviewsAndEventsAsync thêm.
            var genericUsernames = new[] { "TheDrifter", "Lan N.", "Potato" };
            var staleReviews = await context.Reviews
                .Where(r => targetGameIds.Contains(r.GameId) && r.Username != null
                            && genericUsernames.Contains(r.Username!))
                .ToListAsync();
            if (staleReviews.Count > 0)
            {
                context.Reviews.RemoveRange(staleReviews);
                await context.SaveChangesAsync();
            }

            // Batch load toàn bộ Review hiện có vào Dictionary trong RAM (1 query duy nhất).
            var reviewLookup = await context.Reviews
                .Where(r => targetGameIds.Contains(r.GameId) && reviewerIds.Contains(r.UserId))
                .ToDictionaryAsync(r => (r.GameId, r.UserId));

            foreach (var sample in samples)
            {
                if (!gamesByKey.TryGetValue(sample.Key, out var game))
                    continue;

                for (var i = 0; i < sample.Reviews.Count && i < reviewerIds.Count; i++)
                {
                    var seed = sample.Reviews[i];
                    var userId = reviewerIds[i];
                    var isNew = !reviewLookup.TryGetValue((game.Id, userId), out var review);

                    review ??= new Review { GameId = game.Id, UserId = userId };

                    review.Rating = seed.IsRecommended ? 5 : 2;
                    review.Content = seed.Content;
                    review.Avatar = seed.Avatar;
                    review.Username = seed.Username;
                    review.ReviewCount = seed.ReviewCount;
                    review.HoursOnRecord = seed.HoursOnRecord;
                    review.IsRecommended = seed.IsRecommended;
                    review.PostDate = seed.PostDate;
                    review.CreatedAt = DateTime.TryParse(
                        seed.CreatedAt,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                        out var createdAt)
                        ? createdAt
                        : DateTime.UtcNow;

                    // Lượt vote thật được cộng/trừ trực tiếp vào HelpfulCount/FunnyCount,
                    // nên chỉ đặt baseline khi tạo mới để không reset dữ liệu.
                    if (isNew)
                    {
                        review.HelpfulCount = seed.HelpfulCount;
                        review.FunnyCount = seed.FunnyCount;
                        context.Reviews.Add(review);
                        reviewLookup[(game.Id, userId)] = review;
                    }
                }
            }

            await context.SaveChangesAsync();
        }

        private sealed class SteamReviewSeedFile
        {
            public string Key { get; set; } = string.Empty;
            public int AppId { get; set; }
            public string Title { get; set; } = string.Empty;
            public List<SteamReviewSeed> Reviews { get; set; } = new();
        }

        private sealed class SteamReviewSeed
        {
            public string Username { get; set; } = string.Empty;
            public string Avatar { get; set; } = string.Empty;
            public string ReviewCount { get; set; } = string.Empty;
            public string HoursOnRecord { get; set; } = string.Empty;
            public bool IsRecommended { get; set; }
            public string PostDate { get; set; } = string.Empty;
            public int HelpfulCount { get; set; }
            public int FunnyCount { get; set; }
            public string Content { get; set; } = string.Empty;
            public string CreatedAt { get; set; } = string.Empty;
        }

        /// <summary>
        /// Đảm bảo mỗi tab (hot/new/sale) có ít nhất 10 game. Các game bổ sung
        /// không nằm trong Special Offers/Spotlight để giữ đúng 8 card deal.
        /// </summary>
        private static async Task SeedFrostyTabFillersAsync(ApplicationDbContext context)
        {
            var existing = await context.Games.Select(g => g.Title).ToListAsync();
            var publisherId = await context.Users
                .Where(u => u.Username == "admin")
                .Select(u => u.Id)
                .FirstOrDefaultAsync();

            var plan = new (string Group, string Label, int Count)[]
            {
                ("hot", "Top Seller", 7),
                ("new", "New Release", 6),
                ("sale", "Sale Pick", 6)
            };

            string tagsJson = JsonSerializer.Serialize(new[] { "Action", "Frosty", "Adventure" });
            string shotsJson = JsonSerializer.Serialize(new[] { "https://picsum.photos/seed/filler1/900/506", "https://picsum.photos/seed/filler2/900/506" });

            foreach (var p in plan)
            {
                for (var i = 1; i <= p.Count; i++)
                {
                    var key = $"{p.Group}-{i:00}";
                    var title = $"Frosty {p.Label} {i:00}";
                    if (existing.Contains(title))
                        continue;

                    decimal price = 120_000m + (i * 10_000m);
                    context.Games.Add(new Game
                    {
                        Title = title,
                        Description = $"Tựa game băng giá thuộc danh mục {p.Label}, cập nhật cho mùa Frosty Christmas.",
                        CoverImagePath = $"https://picsum.photos/seed/{key}/600/340",
                        Price = price,
                        SalePrice = price / 2,
                        DiscountPercent = 50,
                        Status = "Approved",
                        IsDeleted = false,
                        PublisherId = publisherId,
                        IsFrosty = true,
                        FrostyKey = key,
                        IsSpotlight = false,
                        IsSpecialOffer = false,
                        IsOnSale = true,
                        SaleStartDate = null,
                        SaleEndDate = null,
                        ListGroup = p.Group,
                        Platform = "PC",
                        Developer = "Everstone Studio",
                        PublisherName = "Northwind Interactive",
                        ReleaseDate = "01 Dec, 2026",
                        TrailerUrl = "https://www.youtube.com/embed/ScMzIvxBSi4",
                        ScreenshotsJson = shotsJson,
                        SystemRequirementsJson = "{}",
                        CapsuleTagsJson = tagsJson
                    });
                    existing.Add(title);
                }
            }

            await context.SaveChangesAsync();
        }

        /// <summary>3 review + 2 tin tức cho mỗi game Frosty, idempotent theo nội dung/tiêu đề.</summary>
        private static async Task SeedFrostyReviewsAndEventsAsync(ApplicationDbContext context)
        {
            var games = await context.Games
                .AsNoTracking()
                .Where(g => g.IsFrosty && !g.IsDeleted
                            && (g.FrostyKey == null || !g.FrostyKey.StartsWith("steam-")))
                .ToListAsync();

            if (games.Count == 0)
                return;

            var userIds = await context.Users
                .AsNoTracking()
                .Where(u => u.Username == "player1" || u.Username == "player2" || u.Username == "admin")
                .Select(u => u.Id)
                .ToListAsync();

            int UserAt(int index) => userIds.Count > 0 ? userIds[index % userIds.Count] : 1;

            var reviews = new (string Username, string Seed, string Hours, bool Recommended,
                               int Helpful, int Funny, string Date, string Text)[]
            {
                ("TheDrifter", "rev1", "103.7 hrs on record", true, 75, 4, "13 November", "Cốt truyện hay, chiến đấu mượt nhưng có một số lỗi nhỏ về tối ưu. Vẫn rất đáng chơi trong mùa Noel."),
                ("Lan N.", "rev2", "38.4 hrs on record", true, 21, 1, "10 November", "Cảnh băng giá tuyệt đẹp, chơi cùng bạn bè rất vui. Mua xong là có ngay trong Thư viện."),
                ("Potato", "rev3", "8.6 hrs on record", false, 7, 2, "16 November", "Game đẹp nhưng mình gặp lag khi bật lớp hiệu ứng cao. Chờ bản vá tiếp theo.")
            };

            var events = new (string Title, string Seed, string Date)[]
            {
                ("Version 2.4 | Across Autumn Waters Update Overview", "event1", "25/11/2026"),
                ("Vote to Nominate for the Steam Awards 2026", "event2", "25/11/2026")
            };

            foreach (var game in games)
            {
                var key = game.FrostyKey ?? game.Id.ToString();

                for (var i = 0; i < reviews.Length; i++)
                {
                    var r = reviews[i];
                    var reviewUserId = UserAt(i);

                    // Unique index là (UserId, GameId), nên kiểm tra đúng cặp này
                    // thay vì so nội dung (tránh lỗi seed khi nội dung đổi).
                    if (await context.Reviews.AnyAsync(x => x.GameId == game.Id && x.UserId == reviewUserId))
                        continue;

                    context.Reviews.Add(new Review
                    {
                        UserId = reviewUserId,
                        GameId = game.Id,
                        Rating = r.Recommended ? 5 : 2,
                        Content = r.Text,
                        Avatar = $"https://picsum.photos/seed/{r.Seed}/48/48",
                        Username = r.Username,
                        ReviewCount = "1 review",
                        HoursOnRecord = r.Hours,
                        IsRecommended = r.Recommended,
                        PostDate = r.Date,
                        HelpfulCount = r.Helpful,
                        FunnyCount = r.Funny,
                        CreatedAt = DateTime.UtcNow.AddDays(-(i + 2))
                    });
                }

                foreach (var e in events)
                {
                    if (await context.EventItems.AnyAsync(x => x.GameId == game.Id && x.Title == e.Title))
                        continue;

                    context.EventItems.Add(new EventItem
                    {
                        GameId = game.Id,
                        Title = e.Title,
                        Image = $"https://picsum.photos/seed/{key}{e.Seed}/600/300",
                        Date = e.Date,
                        Source = "Frosty News",
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            await context.SaveChangesAsync();
        }

        private static async Task SeedHistoricalSalesAsync(ApplicationDbContext context)
        {
            if (await context.Orders.AnyAsync(o => o.OrderCode.StartsWith("FS-HIST2-")))
            {
                return;
            }

            // Dọn bộ seed cũ (quy mô nhỏ) nếu có để nâng cấp lên số liệu hàng nghìn bản.
            var oldHistOrders = await context.Orders
                .Where(o => o.OrderCode.StartsWith("FS-HIST-"))
                .ToListAsync();
            if (oldHistOrders.Count > 0)
            {
                var oldIds = oldHistOrders.Select(o => o.Id).ToList();
                var oldKeys = await context.GameKeys.Where(k => k.OrderId.HasValue && oldIds.Contains(k.OrderId.Value)).ToListAsync();
                var oldItems = await context.OrderItems.Where(i => oldIds.Contains(i.OrderId)).ToListAsync();
                if (oldKeys.Count > 0) context.GameKeys.RemoveRange(oldKeys);
                if (oldItems.Count > 0) context.OrderItems.RemoveRange(oldItems);
                context.Orders.RemoveRange(oldHistOrders);
                await context.SaveChangesAsync();
            }

            var games = await context.Games
                .AsNoTracking()
                .Where(g => !g.IsDeleted && g.Status == "Approved" && g.Price > 0)
                .OrderByDescending(g => g.SteamReviewCount)
                .ThenBy(g => g.Id)
                .ToListAsync();

            if (games.Count == 0)
            {
                return;
            }

            var playerRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == "Player");
            if (playerRole is null)
            {
                return;
            }

            var hasher = new PasswordHasher<User>();
            var buyerUsernames = new[] { "gamer_hn", "gamer_hcm", "gamer_dn", "frost_vip", "indie_fan" };
            var buyers = await context.Users
                .Where(u => buyerUsernames.Contains(u.Username))
                .ToListAsync();

            foreach (var uname in buyerUsernames)
            {
                if (buyers.Any(b => b.Username == uname))
                {
                    continue;
                }

                var user = CreateUser(hasher, uname, $"{uname}@pipe.com", $"Khách hàng {uname}", playerRole);
                user.Wallet = new Wallet { Balance = 500_000m };
                user.WalletBalance = 500_000m;
                context.Users.Add(user);
                buyers.Add(user);
            }
            await context.SaveChangesAsync();

            // Trọng số phổ biến dựa trên lượng review thực tế trên Steam + spotlight/sale.
            var weightedPool = new List<Game>();
            for (var i = 0; i < games.Count; i++)
            {
                var g = games[i];
                var weight = i < 8 ? 6 : i < 20 ? 4 : i < 40 ? 2 : 1;
                if (g.IsSpotlight) weight += 2;
                if (g.IsSpecialOffer) weight += 1;
                for (var w = 0; w < weight; w++)
                {
                    weightedPool.Add(g);
                }
            }

            var rng = new Random(20221205);
            var now = DateTime.UtcNow;
            var cursorMonth = new DateTime(2022, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            var ordersToAdd = new List<Order>();
            var seq = 1;

            while (cursorMonth <= endMonth)
            {
                // Tăng trưởng tự nhiên qua các năm 2022 -> 2026 + cao điểm Summer (6-7) & Winter/Autumn (11-12).
                var yearBoost = (cursorMonth.Year - 2022) * 3;
                var seasonalBoost = cursorMonth.Month is 6 or 7 or 11 or 12 ? 7 : 0;
                var ordersInMonth = 14 + yearBoost + seasonalBoost + rng.Next(0, 6);

                var daysInMonth = DateTime.DaysInMonth(cursorMonth.Year, cursorMonth.Month);
                for (var i = 0; i < ordersInMonth; i++)
                {
                    var maxDay = (cursorMonth.Year == now.Year && cursorMonth.Month == now.Month)
                        ? Math.Max(1, now.Day)
                        : daysInMonth;
                    var day = rng.Next(1, maxDay + 1);
                    var createdAt = new DateTime(
                        cursorMonth.Year, cursorMonth.Month, day,
                        rng.Next(8, 23), rng.Next(0, 60), rng.Next(0, 60), DateTimeKind.Utc);

                    if (createdAt > now)
                    {
                        createdAt = now.AddMinutes(-rng.Next(10, 120));
                    }

                    var buyer = buyers[rng.Next(buyers.Count)];
                    var itemCount = rng.NextDouble() < 0.7 ? 1 : (rng.NextDouble() < 0.85 ? 2 : 3);

                    var pickedGames = new HashSet<int>();
                    var orderItems = new List<OrderItem>();
                    decimal total = 0m;

                    for (var k = 0; k < itemCount; k++)
                    {
                        var g = weightedPool[rng.Next(weightedPool.Count)];
                        if (!pickedGames.Add(g.Id))
                        {
                            continue;
                        }

                        var unitPrice = (g.IsOnSale && g.SalePrice.HasValue && g.SalePrice.Value > 0)
                            ? g.SalePrice.Value
                            : g.Price;
                        // Quy mô bán thực tế theo lô đại lý / doanh số hàng nghìn bản cho mỗi tựa game.
                        var qty = g.SteamReviewCount >= 50000
                            ? rng.Next(25, 65)
                            : (g.SteamReviewCount >= 10000 ? rng.Next(15, 40) : rng.Next(6, 22));
                        total += unitPrice * qty;

                        orderItems.Add(new OrderItem
                        {
                            GameId = g.Id,
                            Quantity = qty,
                            UnitPrice = unitPrice
                        });
                    }

                    if (orderItems.Count == 0)
                    {
                        continue;
                    }

                    var statusRoll = rng.NextDouble();
                    var status = statusRoll < 0.88
                        ? "Completed"
                        : (statusRoll < 0.96 ? "Cancelled" : "PendingPayment");

                    var payRoll = rng.NextDouble();
                    var paymentMethod = payRoll < 0.55 ? "VietQR" : (payRoll < 0.85 ? "Wallet" : "Split");
                    var walletAmount = paymentMethod == "Wallet"
                        ? total
                        : (paymentMethod == "Split" ? Math.Round(total * 0.4m, 0, MidpointRounding.AwayFromZero) : 0m);

                    var order = new Order
                    {
                        OrderCode = $"FS-HIST2-{seq++:D5}",
                        UserId = buyer.Id,
                        TotalAmount = total,
                        WalletAmount = walletAmount,
                        PaymentMethod = paymentMethod,
                        Status = status,
                        CustomerEmail = buyer.Email,
                        CreatedAt = createdAt,
                        PaidAt = status == "Completed" ? createdAt.AddMinutes(2) : null,
                        RefundedAt = status == "Cancelled" ? createdAt.AddHours(3) : null,
                        TermsAcceptedAt = createdAt,
                        RewardPointsAwarded = status == "Completed" ? (int)(total / 10000m) * 100 : 0,
                        OrderItems = orderItems
                    };

                    if (status is "Completed" or "Cancelled")
                    {
                        foreach (var oi in orderItems)
                        {
                            order.GameKeys.Add(new GameKey
                            {
                                GameId = oi.GameId,
                                Status = status == "Completed" ? "Active" : "Revoked",
                                Key = $"FS-{seq:D4}-{oi.GameId:D4}-{rng.Next(1000, 9999)}-{rng.Next(1000, 9999)}"
                            });
                        }
                    }

                    ordersToAdd.Add(order);
                }

                cursorMonth = cursorMonth.AddMonths(1);
            }

            // Bổ sung thêm đơn trong 7 ngày gần nhất để biểu đồ Theo Ngày luôn có dữ liệu dày.
            for (var d = 0; d < 7; d++)
            {
                var dayOrders = 3 + rng.Next(1, 5);
                for (var j = 0; j < dayOrders; j++)
                {
                    var buyer = buyers[rng.Next(buyers.Count)];
                    var g = weightedPool[rng.Next(weightedPool.Count)];
                    var unitPrice = (g.IsOnSale && g.SalePrice.HasValue && g.SalePrice.Value > 0)
                        ? g.SalePrice.Value
                        : g.Price;
                    var qty = rng.Next(10, 35);
                    var totalDay = unitPrice * qty;
                    var createdAt = now.Date.AddDays(-d).AddHours(rng.Next(9, 22)).AddMinutes(rng.Next(0, 59));
                    if (createdAt > now) createdAt = now.AddMinutes(-rng.Next(5, 60));

                    var order = new Order
                    {
                        OrderCode = $"FS-HIST2-{seq++:D5}",
                        UserId = buyer.Id,
                        TotalAmount = totalDay,
                        WalletAmount = j % 2 == 0 ? 0m : totalDay,
                        PaymentMethod = j % 2 == 0 ? "VietQR" : "Wallet",
                        Status = "Completed",
                        CustomerEmail = buyer.Email,
                        CreatedAt = createdAt,
                        PaidAt = createdAt.AddMinutes(1),
                        TermsAcceptedAt = createdAt,
                        RewardPointsAwarded = (int)(totalDay / 10000m) * 100,
                        OrderItems = new List<OrderItem>
                        {
                            new() { GameId = g.Id, Quantity = qty, UnitPrice = unitPrice }
                        },
                        GameKeys = new List<GameKey>
                        {
                            new()
                            {
                                GameId = g.Id,
                                Status = "Active",
                                Key = $"FS-{seq:D4}-{g.Id:D4}-{rng.Next(1000, 9999)}-{rng.Next(1000, 9999)}"
                            }
                        }
                    };
                    ordersToAdd.Add(order);
                }
            }

            context.Orders.AddRange(ordersToAdd);
            await context.SaveChangesAsync();

            // Seed mẫu các yêu cầu Refund để Admin thống kê & duyệt/từ chối trên trang /Admin/RefundAdmin.
            if (!await context.SupportTickets.AnyAsync(t => t.Category == "RefundRequest"))
            {
                var completedSample = ordersToAdd.Where(o => o.Status == "Completed").TakeLast(5).ToList();
                var cancelledSample = ordersToAdd.Where(o => o.Status == "Cancelled").TakeLast(3).ToList();

                var refundTickets = new List<SupportTicket>();
                var reasons = new[]
                {
                    "Máy không đủ cấu hình chạy mượt, mong Admin hỗ trợ hoàn tiền về ví.",
                    "Mua nhầm phiên bản game, chưa kích hoạt key.",
                    "Game gặp lỗi crash liên tục trên Windows 11."
                };

                for (var idx = 0; idx < completedSample.Count; idx++)
                {
                    var ord = completedSample[idx];
                    var owner = buyers.First(b => b.Id == ord.UserId);
                    var isRejected = idx == completedSample.Count - 1;
                    refundTickets.Add(new SupportTicket
                    {
                        UserId = owner.Id,
                        Email = owner.Email,
                        Subject = $"Yêu cầu hoàn tiền đơn {ord.OrderCode}",
                        Category = "RefundRequest",
                        Priority = "High",
                        OrderCode = ord.OrderCode,
                        Message = reasons[idx % reasons.Length],
                        Status = isRejected ? "Closed" : "Open",
                        AdminNote = isRejected ? "Từ chối: Đơn hàng đã vượt quá thời hạn hỗ trợ hoàn tiền." : null,
                        CreatedAt = ord.CreatedAt.AddHours(2),
                        ResolvedAt = isRejected ? ord.CreatedAt.AddHours(5) : null
                    });
                }

                foreach (var ord in cancelledSample)
                {
                    var owner = buyers.First(b => b.Id == ord.UserId);
                    refundTickets.Add(new SupportTicket
                    {
                        UserId = owner.Id,
                        Email = owner.Email,
                        Subject = $"Hoàn tiền đơn {ord.OrderCode}",
                        Category = "RefundRequest",
                        Priority = "Medium",
                        OrderCode = ord.OrderCode,
                        Message = "Không còn nhu cầu chơi, đề nghị hoàn tiền về Ví Frosty.",
                        Status = "Resolved",
                        AdminNote = $"Đã duyệt hoàn tiền {ord.TotalAmount:N0} ₫ vào ví.",
                        CreatedAt = ord.CreatedAt.AddHours(1),
                        ResolvedAt = ord.RefundedAt ?? ord.CreatedAt.AddHours(3)
                    });
                }

                context.SupportTickets.AddRange(refundTickets);
                await context.SaveChangesAsync();
            }
        }

        private static async Task SeedInGameItemSalesAsync(ApplicationDbContext context)
        {
            if (await context.InGameItems.AnyAsync())
            {
                return;
            }

            var games = await context.Games
                .Where(g => !g.IsDeleted)
                .OrderBy(g => g.Id)
                .ToListAsync();

            if (games.Count == 0)
            {
                return;
            }

            Game FindGame(string keyword, int fallbackIndex) =>
                games.FirstOrDefault(g => g.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                ?? games[fallbackIndex % games.Count];

            var cs2 = FindGame("Counter-Strike", 0);
            var dota2 = FindGame("Dota 2", 1);
            var elden = FindGame("Elden Ring", 2);
            var cyber = FindGame("Cyberpunk", 3);
            var helldivers = FindGame("HELLDIVERS", 4);
            var gtav = FindGame("Grand Theft Auto", 5);
            var wukong = FindGame("Wukong", 6);
            var bg3 = FindGame("Baldur", 7);

            var catalog = new List<InGameItem>
            {
                new() { GameId = cs2.Id, Name = "AK-47 | Asiimov (Field-Tested)", ItemType = "Skin", Rarity = "Legendary", Price = 1250000m, IsActive = true },
                new() { GameId = cs2.Id, Name = "AWP | Dragon Lore (Souvenir)", ItemType = "Skin", Rarity = "Immortal", Price = 4850000m, IsActive = true },
                new() { GameId = cs2.Id, Name = "Prime Status Upgrade", ItemType = "Bundle", Rarity = "Epic", Price = 375000m, IsActive = true },
                new() { GameId = cs2.Id, Name = "Kilowatt Case Key x10", ItemType = "Currency", Rarity = "Rare", Price = 620000m, IsActive = true },

                new() { GameId = dota2.Id, Name = "Dragonclaw Hook", ItemType = "Cosmetic", Rarity = "Immortal", Price = 3200000m, IsActive = true },
                new() { GameId = dota2.Id, Name = "Crownfall Battle Pass Bundle", ItemType = "BattlePass", Rarity = "Legendary", Price = 540000m, IsActive = true },
                new() { GameId = dota2.Id, Name = "Manifold Paradox Arcana", ItemType = "Skin", Rarity = "Immortal", Price = 890000m, IsActive = true },
                new() { GameId = dota2.Id, Name = "Dota Plus 12 Months", ItemType = "BattlePass", Rarity = "Epic", Price = 980000m, IsActive = true },

                new() { GameId = elden.Id, Name = "Shadow of the Erdtree Expansion", ItemType = "DLC", Rarity = "Legendary", Price = 990000m, IsActive = true },
                new() { GameId = elden.Id, Name = "Digital Artbook & Soundtrack Pack", ItemType = "Bundle", Rarity = "Rare", Price = 290000m, IsActive = true },

                new() { GameId = cyber.Id, Name = "Phantom Liberty Expansion DLC", ItemType = "DLC", Rarity = "Legendary", Price = 690000m, IsActive = true },
                new() { GameId = cyber.Id, Name = "Night City Cyberware Pack", ItemType = "Cosmetic", Rarity = "Epic", Price = 210000m, IsActive = true },

                new() { GameId = helldivers.Id, Name = "2,100 Super Credits Pack", ItemType = "Currency", Rarity = "Epic", Price = 480000m, IsActive = true },
                new() { GameId = helldivers.Id, Name = "Steeled Veterans Premium Warbond", ItemType = "BattlePass", Rarity = "Rare", Price = 250000m, IsActive = true },
                new() { GameId = helldivers.Id, Name = "Super Citizen Edition Upgrade", ItemType = "Bundle", Rarity = "Legendary", Price = 450000m, IsActive = true },

                new() { GameId = gtav.Id, Name = "Megalodon Shark Cash Card (GTA$10M)", ItemType = "Currency", Rarity = "Legendary", Price = 1490000m, IsActive = true },
                new() { GameId = gtav.Id, Name = "Criminal Enterprise Starter Pack", ItemType = "Bundle", Rarity = "Epic", Price = 320000m, IsActive = true },

                new() { GameId = wukong.Id, Name = "Black Myth Digital Deluxe Upgrade", ItemType = "DLC", Rarity = "Epic", Price = 280000m, IsActive = true },
                new() { GameId = wukong.Id, Name = "Bronzecloud Staff Cosmetic Set", ItemType = "Cosmetic", Rarity = "Rare", Price = 150000m, IsActive = true },

                new() { GameId = bg3.Id, Name = "Digital Deluxe Bard & Dice Pack", ItemType = "Bundle", Rarity = "Epic", Price = 240000m, IsActive = true },
                new() { GameId = bg3.Id, Name = "Mask of the Shapeshifter Skin", ItemType = "Skin", Rarity = "Rare", Price = 120000m, IsActive = true }
            };

            context.InGameItems.AddRange(catalog);
            await context.SaveChangesAsync();

            var buyers = await context.Users
                .Where(u => u.Role.Name == "Player")
                .Select(u => u.Id)
                .ToListAsync();

            var rng = new Random(20261205);
            var now = DateTime.UtcNow;
            var startMonth = new DateTime(2022, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var currentMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var methods = new[] { "Wallet", "VietQR", "Mixed" };

            var sales = new List<InGameItemSale>();
            var seq = 1;

            for (var month = startMonth; month <= currentMonth; month = month.AddMonths(1))
            {
                var daysInMonth = month.Year == now.Year && month.Month == now.Month
                    ? Math.Max(1, now.Day)
                    : DateTime.DaysInMonth(month.Year, month.Month);

                var isHoliday = month.Month is 11 or 12 or 1 or 6 or 7;
                var txCount = isHoliday ? rng.Next(26, 38) : rng.Next(18, 28);

                for (var i = 0; i < txCount; i++)
                {
                    var item = catalog[rng.Next(catalog.Count)];
                    var day = rng.Next(1, daysInMonth + 1);
                    var soldAt = new DateTime(month.Year, month.Month, day, rng.Next(0, 24), rng.Next(0, 60), rng.Next(0, 60), DateTimeKind.Utc);
                    if (soldAt > now)
                    {
                        soldAt = now.AddMinutes(-rng.Next(5, 180));
                    }

                    // Quy mô bán hàng nghìn sản phẩm từ 2022 đến nay (mỗi đơn sỉ/lẻ 5-35 vật phẩm, Currency/Key cao hơn)
                    var qty = item.ItemType is "Currency" or "Skin"
                        ? rng.Next(8, 36)
                        : rng.Next(4, 20);

                    var statusRoll = rng.NextDouble();
                    var status = statusRoll < 0.045 ? "Refunded" : "Completed";
                    var method = methods[rng.Next(methods.Length)];

                    sales.Add(new InGameItemSale
                    {
                        InGameItemId = item.Id,
                        UserId = buyers.Count > 0 ? buyers[rng.Next(buyers.Count)] : null,
                        OrderCode = $"ITEM-{soldAt:yyyyMM}-{seq++:D5}",
                        Quantity = qty,
                        UnitPrice = item.Price,
                        TotalAmount = item.Price * qty,
                        PaymentMethod = method,
                        Status = status,
                        SoldAt = soldAt
                    });
                }
            }

            context.InGameItemSales.AddRange(sales);
            await context.SaveChangesAsync();
        }

        private static User CreateUser(
            PasswordHasher<User> hasher,
            string username,
            string email,
            string fullName,
            Role role)
        {
            var user = new User
            {
                Username = username,
                Email = email,
                FullName = fullName,
                Country = "Việt Nam",
                JoinedAt = DateTime.UtcNow,
                SecurityStamp = Guid.NewGuid().ToString("N"),
                IsActive = true,
                Role = role
            };

            // Hash phải tính sau khi đã có đủ thông tin user (PasswordHasher chỉ dùng làm salt/context).
            user.PasswordHash = hasher.HashPassword(user, DefaultPassword);

            return user;
        }
    }
}
