# ERD — Cơ sở dữ liệu PIPE WEB (`Pipe_Web_DB`)

Sơ đồ sau mô tả 11 bảng của schema Code First, gồm PK, FK và các quan hệ 1-1 / 1-N / N-N.

```mermaid
erDiagram
    ROLE          ||--o{ USER            : "có nhiều"
    USER          ||--o| WALLET          : "1-1 ví"
    USER          ||--o{ TOP_UP_REQUEST  : "gửi yêu cầu"
    USER          ||--o{ ORDER           : "đặt hàng"
    USER          ||--o{ REVIEW          : "viết đánh giá"
    ORDER         ||--|{ ORDER_ITEM      : "chứa ít nhất 1 dòng"
    GAME          ||--o{ ORDER_ITEM      : "được mua trong"
    ORDER         ||--o{ GAME_KEY        : "sinh key sau thanh toán"
    GAME          ||--o{ GAME_KEY        : "có các key"
    GAME          ||--o{ REVIEW          : "nhận đánh giá"
    GENRE         }o--o{ GAME            : "N-N qua bảng trung gian"
    GAME          ||--o{ GAME_GENRES     : "liên kết"
    GENRE         ||--o{ GAME_GENRES     : "liên kết"

    ROLE {
        int Id PK
        string Name UK "Admin | Player"
        string Description
    }

    USER {
        int Id PK
        int RoleId FK
        string Username UK
        string PasswordHash "Identity PasswordHasher"
        string Email UK
        string FullName
        bool IsActive
        string Country
        DateTime JoinedAt "default SYSUTCDATETIME()"
        DateTime UpdatedAt
    }

    WALLET {
        int Id PK
        int UserId FK, UK "1-1"
        decimal Balance "decimal(18,2)"
    }

    TOP_UP_REQUEST {
        int Id PK
        int UserId FK
        decimal Amount "decimal(18,2)"
        string Status "Pending | Completed"
        string Description
        DateTime CreatedAt
        DateTime CompletedAt
    }

    GENRE {
        int Id PK
        string Name UK
        string Description
    }

    GAME {
        int Id PK
        string Title
        string Description
        string CoverImagePath
        decimal Price "decimal(18,2)"
        decimal SalePrice "decimal(18,2)"
        string Status "Approved | Draft"
        bool IsDeleted "xóa mềm"
        int PublisherId "scalar, chưa có entity Publisher"
    }

    GAME_GENRES {
        int GameId PK, FK
        int GenreId PK, FK
    }

    ORDER {
        int Id PK
        string OrderCode UK
        int UserId FK
        decimal TotalAmount "decimal(18,2)"
        string Status "Pending | Completed | Cancelled"
        string Note
        DateTime CreatedAt
    }

    ORDER_ITEM {
        int Id PK
        int OrderId FK
        int GameId FK
        int Quantity
        decimal UnitPrice "decimal(18,2)"
    }

    GAME_KEY {
        int Id PK
        string Key UK "GUID uppercase"
        string Status "Sold"
        int GameId FK
        int OrderId FK "nullable — SetNull"
    }

    REVIEW {
        int Id PK
        int UserId FK, UK "unique (UserId, GameId)"
        int GameId FK
        int Rating "CHECK 1..5"
        string Content "nvarchar(1000)"
        DateTime CreatedAt
        DateTime UpdatedAt
    }
```

## Ghi chú quan hệ

| Quan hệ | Loại | Xử lý khi xóa |
|---|---|---|
| `Role → User` | 1-N | `Restrict` (không xóa role đang có user) |
| `User → Wallet` | 1-1 | `Cascade` (UserId là unique) |
| `User → Order` | 1-N | `Cascade` |
| `User → TopUpRequest` | 1-N | `Cascade` |
| `User → Review` | 1-N | `Cascade` |
| `Game → OrderItem` | 1-N | `Restrict` (giữ lịch sử bán) |
| `Game → GameKey` | 1-N | `Restrict` |
| `Game → Review` | 1-N | `Restrict` |
| `Order → OrderItem` | 1-N | `Cascade` |
| `Order → GameKey` | 1-N | `SetNull` (OrderId nullable) |
| `Game ↔ Genre` | N-N | Bảng trung gian `GameGenres`, PK composite |

Ràng buộc đặc biệt:
- `IX_Users_Username`, `IX_Users_Email`, `IX_Roles_Name`, `IX_Genres_Name`, `IX_Orders_OrderCode`, `IX_GameKeys_Key`: unique.
- `IX_Reviews_UserId_GameId`: **unique** (mỗi user chỉ 1 review / game).
- `CK_Reviews_Rating`: `Rating >= 1 AND Rating <= 5`.
