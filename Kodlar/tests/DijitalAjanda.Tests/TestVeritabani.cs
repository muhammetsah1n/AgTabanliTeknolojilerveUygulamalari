using DijitalAjanda.Web.Data;
using DijitalAjanda.Web.Models.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DijitalAjanda.Tests;

// Servis testleri için bellekte çalışan SQLite veritabanı. Her test kendi boş veritabanını alır;
// gerçek PostgreSQL'e dokunulmaz. Bağlantı açık kaldığı sürece veritabanı yaşar.
public sealed class TestVeritabani : IDisposable
{
    public const string Ali = "kullanici-ali";
    public const string Ayse = "kullanici-ayse";

    private readonly SqliteConnection _baglanti;

    public TestVeritabani()
    {
        _baglanti = new SqliteConnection("DataSource=:memory:");
        _baglanti.Open();
        using var db = YeniBaglam();
        db.Database.EnsureCreated();
        db.Users.AddRange(
            new Kullanici { Id = Ali, UserName = "ali@ornek.com", Email = "ali@ornek.com", AdSoyad = "Ali Yılmaz" },
            new Kullanici { Id = Ayse, UserName = "ayse@ornek.com", Email = "ayse@ornek.com", AdSoyad = "Ayşe Kaya" });
        db.SaveChanges();
    }

    // Her çağrı yeni bir DbContext verir; böylece kaydedilen veri gerçekten veritabanından okunur
    public AjandaDbContext YeniBaglam() =>
        new(new DbContextOptionsBuilder<AjandaDbContext>().UseSqlite(_baglanti).Options);

    public void Dispose() => _baglanti.Dispose();
}
