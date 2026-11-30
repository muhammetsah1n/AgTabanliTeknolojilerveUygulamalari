using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DijitalAjanda.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class StickerGorunumu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Stickerlar_KullaniciId",
                table: "Stickerlar");

            migrationBuilder.AddColumn<int>(
                name: "Gorunum",
                table: "Stickerlar",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Stickerlar_KullaniciId_Gorunum_Tarih",
                table: "Stickerlar",
                columns: new[] { "KullaniciId", "Gorunum", "Tarih" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Stickerlar_KullaniciId_Gorunum_Tarih",
                table: "Stickerlar");

            migrationBuilder.DropColumn(
                name: "Gorunum",
                table: "Stickerlar");

            migrationBuilder.CreateIndex(
                name: "IX_Stickerlar_KullaniciId",
                table: "Stickerlar",
                column: "KullaniciId");
        }
    }
}
