using DijitalAjanda.Web.Services;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace DijitalAjanda.Tests;

// Render'ın verdiği "postgres://" adresinin Npgsql bağlantı dizesine çevrilmesi
public class BaglantiDizesiTestleri
{
    private static IConfiguration Yapilandirma(Dictionary<string, string?> degerler) =>
        new ConfigurationBuilder().AddInMemoryCollection(degerler).Build();

    [Fact]
    public void PostgresAdresi_ParcalarinaAyrilir()
    {
        var dizi = new NpgsqlConnectionStringBuilder(
            BaglantiDizesi.Coz("postgres://ajanda_kullanici:gizli123@dpg-abc123-a:5432/dijital_ajanda"));

        Assert.Equal("dpg-abc123-a", dizi.Host);
        Assert.Equal(5432, dizi.Port);
        Assert.Equal("dijital_ajanda", dizi.Database);
        Assert.Equal("ajanda_kullanici", dizi.Username);
        Assert.Equal("gizli123", dizi.Password);
        Assert.Equal(SslMode.Prefer, dizi.SslMode);
    }

    [Fact]
    public void PortYoksa5432_SifredekiOzelKarakterlerCozulur()
    {
        var dizi = new NpgsqlConnectionStringBuilder(
            BaglantiDizesi.Coz("postgresql://kullanici:p%40ss%3Aword@sunucu.oregon-postgres.render.com/ajanda?sslmode=require"));

        Assert.Equal(5432, dizi.Port);
        Assert.Equal("p@ss:word", dizi.Password);
        Assert.Equal(SslMode.Require, dizi.SslMode);
    }

    [Fact]
    public void NpgsqlBiciminiOlduguGibiBirakir()
    {
        const string yerel = "Host=localhost;Port=5432;Database=dijital_ajanda;Username=postgres;Password=x";
        Assert.Equal(yerel, BaglantiDizesi.Coz(yerel));
    }

    [Fact]
    public void Bul_OnceDefaultConnection_YoksaDatabaseUrl()
    {
        var ikisi = Yapilandirma(new()
        {
            ["ConnectionStrings:DefaultConnection"] = "Host=yerel;Database=a",
            ["DATABASE_URL"] = "postgres://u:p@uzak/b"
        });
        var yalnizUrl = Yapilandirma(new() { ["DATABASE_URL"] = "postgres://u:p@uzak/b" });

        Assert.Equal("Host=yerel;Database=a", BaglantiDizesi.Bul(ikisi));
        Assert.Equal("uzak", new NpgsqlConnectionStringBuilder(BaglantiDizesi.Bul(yalnizUrl)).Host);
        Assert.Null(BaglantiDizesi.Bul(Yapilandirma(new())));
    }
}
