using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Main.Data.Migrations
{
    /// <inheritdoc />
    public partial class SyncWalletBalances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Trang /Wallet đọc từ bảng Wallets, còn trang thanh toán đọc từ Users.WalletBalance.
            // Đồng bộ để nút "Thanh toán bằng ví" không bị ẩn khi 2 nguồn bị lệch (seed cũ).
            migrationBuilder.Sql(@"
                UPDATE u
                SET u.WalletBalance = w.Balance
                FROM Users AS u
                INNER JOIN Wallets AS w ON w.UserId = u.Id
                WHERE u.WalletBalance <> w.Balance;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Không thể khôi phục các giá trị số dư cũ đã bị lệch.
        }
    }
}
