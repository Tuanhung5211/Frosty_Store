# Kiến trúc hệ thống PIPE WEB

Sơ đồ luồng từ UI → Controller → Service/Data → SQL Server và các thành phần bên ngoài.

```mermaid
flowchart TD
    subgraph UI["UI Layer — Razor Views (.cshtml)"]
        V_STORE["Store / Detail / Reviews - Views/Home"]
        V_AUTH["Auth: Login, Register, AccessDenied - Views/Auth"]
        V_PLAYER["Library / Wallet / Order History / Profile - Views/..."]
        V_TOP["Top Charts - Views/TopCharts (DataTables)"]
        V_ADMIN["Admin Area: Dashboard / Game / OrderAdmin - Areas/Admin/Views"]
        V_SHARED["Shared: _Layout, _AdminLayout, _StarRating"]
    end

    subgraph CTRL["Controller Layer (ASP.NET Core MVC)"]
        C_HOME["HomeController - Store, Detail, Privacy"]
        C_AUTH["AuthController - Login, Register, Logout"]
        C_CART["CartController - Session cart"]
        C_ORDER["OrderController - Checkout, SimulatePayment, History"]
        C_WALLET["WalletController - Index, TopUp"]
        C_LIB["LibraryController - GameKey"]
        C_PROFILE["ProfileController - Profile, ChangePassword"]
        C_REVIEW["ReviewController - SubmitReview, DeleteReview"]
        C_TOP["TopChartsController - public"]
        C_ADMIN["Admin/Dashboard, Admin/Game, Admin/OrderAdmin"]
    end

    subgraph SVC["Services & Helpers"]
        S_CART["CartService (ICartService)<br/>Session-based"]
        S_MAIL["EmailService (IEmailService)<br/>MailKit 4.18.2"]
        S_QR["VietQrHelper<br/>EMVCo TLV + CRC16-CCITT"]
        S_DAPPER["TopChartRepository<br/>Dapper 2.1.66 — raw SQL TOP(@Top)"]
        S_HASH["IPasswordHasher&lt;User&gt;<br/>ASP.NET Identity"]
    end

    subgraph DATA["Data Layer — EF Core 10 Code First"]
        D_CTX["ApplicationDbContext<br/>11 DbSet + Fluent API config"]
        D_SEED["DbSeeder (idempotent)"]
        D_MIG["Migrations<br/>InitialCreate / AddTopUpRequest / AddUserProfileFields / AddReview"]
    end

    subgraph DB["Database"]
        SQL[("SQL Server LocalDB<br/>Pipe_Web_DB")]
    end

    subgraph EXT["External Systems"]
        SMTP["SMTP Gmail (có thể bật/tắt)"]
        BANK["App ngân hàng VietQR<br/>quét mã thật"]
        CDN["CDN tĩnh local<br/>Bootstrap 5 / Chart.js 4 / DataTables 2"]
    end

    V_STORE --> C_HOME
    V_STORE --> C_CART
    V_AUTH --> C_AUTH
    V_PLAYER --> C_LIB
    V_PLAYER --> C_WALLET
    V_PLAYER --> C_ORDER
    V_PLAYER --> C_PROFILE
    V_TOP --> C_TOP
    V_ADMIN --> C_ADMIN

    C_HOME --> S_DAPPER
    C_HOME --> D_CTX
    C_AUTH --> S_HASH
    C_AUTH --> D_CTX
    C_CART --> S_CART
    C_ORDER --> S_CART
    C_ORDER --> S_QR
    C_ORDER --> S_MAIL
    C_ORDER --> D_CTX
    C_WALLET --> S_QR
    C_WALLET --> D_CTX
    C_LIB --> D_CTX
    C_PROFILE --> S_HASH
    C_PROFILE --> D_CTX
    C_REVIEW --> D_CTX
    C_TOP --> S_DAPPER
    C_ADMIN --> D_CTX

    S_DAPPER -->|"SqlConnection + Query&lt;T&gt;"| SQL
    D_CTX -->|"EF Core LINQ / SaveChanges"| SQL
    D_SEED --> D_CTX
    D_MIG --> SQL
    S_MAIL -->|"SMTP"| SMTP
    S_QR -->|"mã QR EMVCo"| BANK
    CDN --> UI
```

## Giải thích luồng chính

| Luồng | Chu trình |
|---|---|
| Mua game | `Store/Detail` → `CartService` (Session) → `OrderController.Checkout` → VietQR + email → `SimulatePayment` (transaction: trừ ví, đổi `Order.Status`, sinh `GameKey`) → `Library` |
| Nạp tiền | `WalletController.CreateTopUp` → VietQR → `SimulateTopUp` (credit ví, `CompletedAt`) |
| Đánh giá | `HomeController.Detail` kiểm tra `HasPurchased` (GameKey + Order Completed) → `ReviewController.SubmitReview` upsert theo `(UserId, GameId)` |
| Top Charts | `TopChartsController` → `TopChartRepository` (Dapper raw SQL) → `SqlConnection` → HTML + DataTables |
| Admin | Area `Admin`, route `{area:exists}/...`, `[Authorize(Roles="Admin")]` → Dashboard (Chart.js) / Game / OrderAdmin |

## Công nghệ theo layer

- **UI**: Razor `.cshtml`, Bootstrap 5 dark theme, Bootstrap Icons, Chart.js 4.6.1, DataTables 2.3.4.
- **Controller**: ASP.NET Core MVC 10, Cookie Authentication + claim `NameIdentifier`/`Name`/`Role`; FluentValidation 12.2.0 (`RegisterRequestValidator`, `TopUpValidator`) đăng ký qua `AddValidatorsFromAssemblyContaining`.
- **Service**: `CartService` (Session), `EmailService` (MailKit), `VietQrHelper` (EMVCo + CRC16), `TopChartRepository` (Dapper), `PasswordHasher<User>`.
- **Data**: EF Core 10 Code First, Fluent API, `DbSeeder`, 4 migrations.
- **DB**: SQL Server LocalDB `Pipe_Web_DB`.
