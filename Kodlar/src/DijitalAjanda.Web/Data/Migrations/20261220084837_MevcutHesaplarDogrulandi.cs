using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DijitalAjanda.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class MevcutHesaplarDogrulandi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // E-posta doğrulaması zorunlu hale geldi; bu tarihten önce açılmış hesaplar doğrulanmış sayılır,
            // böylece mevcut kullanıcılar dışarıda kalmaz. Şema değişikliği yok, yalnızca veri güncellenir.
            migrationBuilder.Sql("UPDATE \"AspNetUsers\" SET \"EmailConfirmed\" = TRUE WHERE \"EmailConfirmed\" = FALSE;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Hangi hesabın önceden doğrulanmamış olduğu bilinmediği için geri alınacak bir şey yok
        }
    }
}
