using Main.Data;
using Main.Data.Dapper;
using Main.Models.Entities;
using Main.Services;
using Main.Validators;
using FrostyStore.Helpers;
using FluentValidation;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.StaticFiles;
using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// Frosty Store: nạp cấu hình VietQR từ appsettings.json (khóa "VietQR")
FrostyVietQRHelper.Configure(builder.Configuration);

// Add services to the container.
builder.Services.AddControllersWithViews();

// i18n: tiếng Việt là mặc định, hỗ trợ thêm en-US.
var supportedCultures = new[] { new CultureInfo("vi-VN"), new CultureInfo("en-US") };
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture("vi-VN");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
    options.RequestCultureProviders = new List<IRequestCultureProvider>
    {
        new CookieRequestCultureProvider(),
        new QueryStringRequestCultureProvider(),
        new AcceptLanguageHeaderRequestCultureProvider()
    };
});

// SQLite là mặc định thân thiện với Docker/Linux. Vẫn hỗ trợ SQL Server khi được cấu hình rõ ràng.
var configuredConnection = builder.Configuration.GetConnectionString("DefaultConnection");
var useSqlite = string.IsNullOrWhiteSpace(configuredConnection)
    || configuredConnection.Contains("(localdb)", StringComparison.OrdinalIgnoreCase)
    || configuredConnection.Contains(".db", StringComparison.OrdinalIgnoreCase)
    || configuredConnection.Contains("Filename=", StringComparison.OrdinalIgnoreCase);
var sqliteConnection = string.IsNullOrWhiteSpace(configuredConnection)
    || configuredConnection.Contains("(localdb)", StringComparison.OrdinalIgnoreCase)
    ? "Data Source=pipeweb.db"
    : configuredConnection;

if (!useSqlite)
{
    try
    {
        var probe = new SqlConnectionStringBuilder(configuredConnection) { ConnectTimeout = 3 };
        await using var connection = new SqlConnection(probe.ConnectionString);
        await connection.OpenAsync();
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine($"SQL Server không khả dụng ({exception.GetType().Name}); chuyển sang SQLite Data Source=pipeweb.db.");
        useSqlite = true;
        sqliteConnection = "Data Source=pipeweb.db";
    }
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (useSqlite)
        options.UseSqlite(sqliteConnection);
    else
        options.UseSqlServer(configuredConnection);
});

// Cookie Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Auth/Login";
        options.LogoutPath = "/Auth/Logout";
        options.AccessDeniedPath = "/Auth/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
    });

// PasswordHasher dùng chung qua DI (chuẩn ASP.NET Core)
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// Giỏ hàng: bảng CartItems qua EF Core.
builder.Services.AddTransient<IEmailService, EmailService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ILibraryService, LibraryService>();
builder.Services.AddScoped<IOrderFulfillmentService, OrderFulfillmentService>();
builder.Services.AddScoped<IImageValidator, ImageValidator>();
builder.Services.AddScoped<IExcelReportService, ExcelReportService>();
builder.Services.AddScoped<IPdfReportService, PdfReportService>();

// Frosty AI Assistant: typed HttpClient cho Gemini + Local Rule Engine fallback.
builder.Services.AddHttpClient<IAiService, AiService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
});

// Auto-cancel đơn PendingPayment quá 15 phút (chạy ngầm mỗi 1 phút)
builder.Services.AddHostedService<OrderCleanupBackgroundService>();

// Dapper repository cho trang Top Charts (raw SQL)
builder.Services.AddScoped<TopChartRepository>();

// FluentValidation (đăng ký tất cả validator trong assembly)
builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();

// QuestPDF: dùng giấy phép Community (miễn phí cho dự án học tập)
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var app = builder.Build();

// Cảnh báo cấu hình webhook yếu/thiếu — production phải đặt Payment__WebhookSecret đủ mạnh.
var webhookSecret = app.Configuration["Payment:WebhookSecret"];
if (string.IsNullOrWhiteSpace(webhookSecret)
    || webhookSecret.Length < 32
    || webhookSecret.Contains("CHANGE_ME", StringComparison.OrdinalIgnoreCase))
{
    app.Logger.LogWarning(
        "Payment:WebhookSecret chưa được cấu hình an toàn. Hãy đặt biến môi trường Payment__WebhookSecret với khóa >= 32 ký tự trước khi triển khai.");
}

// Seed dữ liệu mẫu khi khởi động (idempotent).
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (useSqlite)
        await context.Database.EnsureCreatedAsync();
    else
        await context.Database.MigrateAsync();
    await DbSeeder.SeedAsync(context);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseStatusCodePagesWithReExecute("/Home/NotFoundPage", "?statusCode={0}");

// Steam Store trả ảnh .avif; bổ sung MIME để mọi trình duyệt hiển thị đúng.
var avifContentTypes = new FileExtensionContentTypeProvider();
avifContentTypes.Mappings[".avif"] = "image/avif";
app.UseWhen(
    context => context.Request.Path.Value?.EndsWith(".avif", StringComparison.OrdinalIgnoreCase) == true,
    branch => branch.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = avifContentTypes }));

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Revoke mọi cookie cũ khi mật khẩu/thông tin xác thực thay đổi (SecurityStamp mismatch).
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var stampClaim = context.User.FindFirst("SecurityStamp")?.Value;
        var idClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        var stillValid = !string.IsNullOrEmpty(stampClaim)
                         && int.TryParse(idClaim, out var userId)
                         && await context.RequestServices
                             .GetRequiredService<ApplicationDbContext>().Users
                             .AsNoTracking()
                             .AnyAsync(u => u.Id == userId && u.SecurityStamp == stampClaim);

        if (!stillValid)
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            context.Response.Redirect("/Auth/Login");
            return;
        }
    }

    await next();
});

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
