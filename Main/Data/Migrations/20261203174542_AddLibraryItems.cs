using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Main.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLibraryItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LibraryItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    GameId = table.Column<int>(type: "int", nullable: false),
                    OrderId = table.Column<int>(type: "int", nullable: true),
                    PurchasePrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    AcquiredAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LibraryItems_Games_GameId",
                        column: x => x.GameId,
                        principalTable: "Games",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LibraryItems_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_LibraryItems_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LibraryItems_AcquiredAt",
                table: "LibraryItems",
                column: "AcquiredAt");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryItems_GameId",
                table: "LibraryItems",
                column: "GameId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryItems_OrderId",
                table: "LibraryItems",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryItems_UserId_GameId",
                table: "LibraryItems",
                columns: new[] { "UserId", "GameId" },
                unique: true);

            // Chuyển dữ liệu cũ: mọi đơn đã hoàn tất đều trở thành quyền sở hữu
            // trong thư viện, thay cho cơ chế GameKey trước đây.
            migrationBuilder.Sql("""
                INSERT INTO LibraryItems (UserId, GameId, OrderId, PurchasePrice, AcquiredAt)
                SELECT o.UserId,
                       oi.GameId,
                       MIN(o.Id),
                       MIN(oi.UnitPrice),
                       MIN(o.CreatedAt)
                FROM OrderItems AS oi
                INNER JOIN Orders AS o ON o.Id = oi.OrderId
                WHERE o.Status = 'Completed'
                GROUP BY o.UserId, oi.GameId;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LibraryItems");
        }
    }
}
