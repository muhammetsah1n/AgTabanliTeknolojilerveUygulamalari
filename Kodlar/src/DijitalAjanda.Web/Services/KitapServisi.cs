using DijitalAjanda.Web.Data;
using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Aliskanliklar;
using DijitalAjanda.Web.Models.ViewModels.Kitaplik;
using Microsoft.EntityFrameworkCore;

namespace DijitalAjanda.Web.Services;

public class KitapServisi : IKitapServisi
{
    private readonly AjandaDbContext _db;

    public KitapServisi(AjandaDbContext db)
    {
        _db = db;
    }

    public async Task<KitaplikViewModel> RaflariGetirAsync(string kullaniciId)
    {
        var kayitlar = await _db.Kitaplar
            .AsNoTracking()
            .Where(k => k.KullaniciId == kullaniciId)
            .OrderBy(k => k.EklenmeTarihi).ThenBy(k => k.Id)
            .ToListAsync();

        var ogeler = kayitlar.Select(k => new RafOgesi
        {
            Id = k.Id,
            Baslik = k.Baslik,
            YazarYonetmen = k.YazarYonetmen,
            Tur = k.Tur,
            Puan = k.Puan,
            RenkSinifi = AliskanlikRenkleri.Bul(k.SirtRengi).Sinif
        }).ToList();

        return new KitaplikViewModel
        {
            Kitaplar = ogeler.Where(o => o.Tur == KitapTuru.Kitap).ToList(),
            Filmler = ogeler.Where(o => o.Tur == KitapTuru.Film).ToList()
        };
    }

    public Task<Kitap?> GetirAsync(string kullaniciId, int id) =>
        _db.Kitaplar.AsNoTracking().FirstOrDefaultAsync(k => k.Id == id && k.KullaniciId == kullaniciId);

    public async Task<int> EkleAsync(string kullaniciId, KitapFormu form)
    {
        var kitap = new Kitap { KullaniciId = kullaniciId, EklenmeTarihi = DateTime.UtcNow };
        FormdanAktar(form, kitap);
        _db.Kitaplar.Add(kitap);
        await _db.SaveChangesAsync();
        return kitap.Id;
    }

    public async Task<bool> GuncelleAsync(string kullaniciId, int id, KitapFormu form)
    {
        var kitap = await _db.Kitaplar.FirstOrDefaultAsync(k => k.Id == id && k.KullaniciId == kullaniciId);
        if (kitap is null) return false;

        FormdanAktar(form, kitap);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SilAsync(string kullaniciId, int id)
    {
        var silinen = await _db.Kitaplar
            .Where(k => k.Id == id && k.KullaniciId == kullaniciId)
            .ExecuteDeleteAsync();
        return silinen > 0;
    }

    // Boşluklar temizlenir; boş yazar alanı null kaydedilir; puan 0–5, renk listedeki renklerden biri olur
    private static void FormdanAktar(KitapFormu form, Kitap kitap)
    {
        kitap.Baslik = form.Baslik.Trim();
        kitap.YazarYonetmen = string.IsNullOrWhiteSpace(form.YazarYonetmen) ? null : form.YazarYonetmen.Trim();
        kitap.Tur = form.Tur;
        kitap.Puan = Math.Clamp(form.Puan, 0, 5);
        kitap.SirtRengi = AliskanlikRenkleri.Bul(form.SirtRengi).Kod;
    }
}
