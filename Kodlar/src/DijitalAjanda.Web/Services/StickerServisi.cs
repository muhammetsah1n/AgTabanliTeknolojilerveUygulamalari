using DijitalAjanda.Web.Data;
using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Bugun;
using Microsoft.EntityFrameworkCore;

namespace DijitalAjanda.Web.Services;

public class StickerServisi : IStickerServisi
{
    private readonly AjandaDbContext _db;
    private readonly IGorselDeposu _depo;

    public StickerServisi(AjandaDbContext db, IGorselDeposu depo)
    {
        _db = db;
        _depo = depo;
    }

    public Task<List<StickerOge>> ListeleAsync(string kullaniciId, Gorunum gorunum, DateOnly tarih)
    {
        var sayfa = StickerAyarlari.Veritabani(gorunum);
        var sayfaTarihi = StickerAyarlari.SayfaTarihi(gorunum, tarih);
        return _db.Stickerlar.AsNoTracking()
            .Where(s => s.KullaniciId == kullaniciId && s.Gorunum == sayfa && s.Tarih == sayfaTarihi)
            .OrderBy(s => s.Id)
            .Select(s => new StickerOge { Id = s.Id, Src = s.GorselYolu, X = s.KonumX, Y = s.KonumY })
            .ToListAsync();
    }

    public async Task<StickerEklemeSonucu> EkleAsync(string kullaniciId, Gorunum gorunum, DateOnly tarih, IFormFile gorsel,
        double x, double y)
    {
        var sayfa = StickerAyarlari.Veritabani(gorunum);
        var sayfaTarihi = StickerAyarlari.SayfaTarihi(gorunum, tarih);
        var mevcut = await _db.Stickerlar.CountAsync(s =>
            s.KullaniciId == kullaniciId && s.Gorunum == sayfa && s.Tarih == sayfaTarihi);
        if (mevcut >= StickerAyarlari.SayfaBasinaEnFazla)
        {
            return new StickerEklemeSonucu(null, $"Bir sayfaya en fazla {StickerAyarlari.SayfaBasinaEnFazla} sticker yapıştırılabilir.");
        }

        var kayit = await _depo.KaydetAsync(gorsel);
        if (!kayit.Basarili) return new StickerEklemeSonucu(null, kayit.Hata);

        var sticker = new Sticker
        {
            KullaniciId = kullaniciId,
            Gorunum = sayfa,
            Tarih = sayfaTarihi,
            GorselYolu = kayit.Yol!,
            KonumX = StickerAyarlari.XSinirla(x),
            KonumY = StickerAyarlari.YSinirla(y)
        };
        _db.Stickerlar.Add(sticker);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch
        {
            // Kayıt yazılamazsa diskte sahipsiz dosya kalmasın
            _depo.Sil(kayit.Yol!);
            throw;
        }

        return new StickerEklemeSonucu(
            new StickerOge { Id = sticker.Id, Src = sticker.GorselYolu, X = sticker.KonumX, Y = sticker.KonumY }, null);
    }

    public async Task<bool> TasiAsync(string kullaniciId, int id, double x, double y)
    {
        var x2 = StickerAyarlari.XSinirla(x);
        var y2 = StickerAyarlari.YSinirla(y);
        var guncellenen = await _db.Stickerlar
            .Where(s => s.Id == id && s.KullaniciId == kullaniciId)
            .ExecuteUpdateAsync(s => s.SetProperty(k => k.KonumX, x2).SetProperty(k => k.KonumY, y2));
        return guncellenen > 0;
    }

    public async Task<bool> SilAsync(string kullaniciId, int id)
    {
        var sticker = await _db.Stickerlar.FirstOrDefaultAsync(s => s.Id == id && s.KullaniciId == kullaniciId);
        if (sticker is null) return false;

        _db.Stickerlar.Remove(sticker);
        await _db.SaveChangesAsync();
        _depo.Sil(sticker.GorselYolu);
        return true;
    }
}
