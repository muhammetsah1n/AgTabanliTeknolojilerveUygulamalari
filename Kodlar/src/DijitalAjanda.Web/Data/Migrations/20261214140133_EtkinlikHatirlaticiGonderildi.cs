using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DijitalAjanda.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class EtkinlikHatirlaticiGonderildi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "HatirlaticiGonderildi",
                table: "Etkinlikler",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HatirlaticiGonderildi",
                table: "Etkinlikler");
        }
    }
}
