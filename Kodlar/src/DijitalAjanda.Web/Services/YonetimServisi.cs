using DijitalAjanda.Web.Data;
using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Yonetim;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DijitalAjanda.Web.Services;

public class YonetimServisi : IYonetimServisi
{
    private readonly AjandaDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYonetici;

    public YonetimServisi(AjandaDbContext db, UserManager<Kullanici> kullaniciYonetici)
    {
        _db = db;
        _kullaniciYonetici = kullaniciYonetici;
    }

    public async Task<YonetimOzeti> OzetGetirAsync()
    {
        // Aynı DbContext üzerinde sorgular sırayla çalıştırılır
        return new YonetimOzeti
        {
            KullaniciSayisi = await _db.Users.CountAsync(),
            AktifKullaniciSayisi = await _db.Users.CountAsync(u => u.AktifMi),
            GorevSayisi = await _db.Gorevler.CountAsync(),
            EtkinlikSayisi = await _db.Etkinlikler.CountAsync(),
            NotSayisi = await _db.Notlar.CountAsync(),
            AliskanlikSayisi = await _db.Aliskanliklar.CountAsync(),
            OkunmamisMesajSayisi = await OkunmamisMesajSayisiAsync()
        };
    }

    // ---------- Kullanıcılar ----------

    public async Task<SayfaliListe<KullaniciSatiri>> KullanicilariListeleAsync(string? arama, KullaniciDurumFiltresi durum, int sayfa)
    {
        var adminRolId = await AdminRolIdAsync();
        var sorgu = _db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var desen = YonetimKurallari.AramaDeseni(arama);
            sorgu = sorgu.Where(u => EF.Functions.ILike(u.AdSoyad, desen) || EF.Functions.ILike(u.Email!, desen));
        }

        sorgu = durum switch
        {
            KullaniciDurumFiltresi.Aktif => sorgu.Where(u => u.AktifMi),
            KullaniciDurumFiltresi.Pasif => sorgu.Where(u => !u.AktifMi),
            KullaniciDurumFiltresi.Admin => sorgu.Where(u => _db.UserRoles.Any(r => r.UserId == u.Id && r.RoleId == adminRolId)),
            _ => sorgu
        };

        var toplam = await sorgu.CountAsync();
        var boyut = YonetimKurallari.KullaniciSayfaBoyutu;
        var gecerliSayfa = SayfaliListe<KullaniciSatiri>.GecerliSayfa(sayfa, boyut, toplam);

        var ogeler = await sorgu
            .OrderBy(u => u.KayitTarihi).ThenBy(u => u.Id)
            .Skip((gecerliSayfa - 1) * boyut).Take(boyut)
            .Select(u => new KullaniciSatiri
            {
                Id = u.Id,
                AdSoyad = u.AdSoyad,
                Email = u.Email ?? string.Empty,
                KayitTarihi = u.KayitTarihi,
                SonGirisTarihi = u.SonGirisTarihi,
                AktifMi = u.AktifMi,
                EpostaDogrulandiMi = u.EmailConfirmed,
                AdminMi = _db.UserRoles.Any(r => r.UserId == u.Id && r.RoleId == adminRolId)
            })
            .ToListAsync();

        return new SayfaliListe<KullaniciSatiri>(ogeler, gecerliSayfa, boyut, toplam);
    }

    public async Task<IslemSonucu> AktiflikAyarlaAsync(string yapanId, string hedefId, bool aktif)
    {
        if (YonetimKurallari.AktiflikHatasi(yapanId, hedefId, aktif) is string hata) return IslemSonucu.Hata(hata);

        var kullanici = await _kullaniciYonetici.FindByIdAsync(hedefId);
        if (kullanici is null) return IslemSonucu.Hata("Kullanıcı bulunamadı.");

        if (kullanici.AktifMi != aktif)
        {
            kullanici.AktifMi = aktif;
            var sonuc = await _kullaniciYonetici.UpdateAsync(kullanici);
            if (!sonuc.Succeeded) return IslemSonucu.Hata("Kullanıcı güncellenemedi.");

            // Pasifleştirilen kullanıcının açık oturumları kapanır (güvenlik damgası değişince çerez geçersiz olur)
            if (!aktif) await _kullaniciYonetici.UpdateSecurityStampAsync(kullanici);
        }

        return IslemSonucu.Tamam(aktif
            ? $"{kullanici.AdSoyad} yeniden aktif."
            : $"{kullanici.AdSoyad} pasifleştirildi; artık giriş yapamaz.");
    }

    public async Task<IslemSonucu> AdminRoluAyarlaAsync(string yapanId, string hedefId, bool admin)
    {
        if (YonetimKurallari.RolHatasi(yapanId, hedefId, admin) is string hata) return IslemSonucu.Hata(hata);

        var kullanici = await _kullaniciYonetici.FindByIdAsync(hedefId);
        if (kullanici is null) return IslemSonucu.Hata("Kullanıcı bulunamadı.");

        var adminMi = await _kullaniciYonetici.IsInRoleAsync(kullanici, Roller.Admin);
        if (adminMi != admin)
        {
            var sonuc = admin
                ? await _kullaniciYonetici.AddToRoleAsync(kullanici, Roller.Admin)
                : await _kullaniciYonetici.RemoveFromRoleAsync(kullanici, Roller.Admin);
            // Kullanıcının açık oturumu yeni rolü bir dakika içinde alır (Program.cs: güvenlik damgası kontrolü
            // oturumdaki rolleri de yeniler); güvenlik damgası değiştirilmez, yoksa oturumu kapanırdı
            if (!sonuc.Succeeded) return IslemSonucu.Hata("Rol değiştirilemedi.");
        }

        return IslemSonucu.Tamam(admin
            ? $"{kullanici.AdSoyad} artık yönetici."
            : $"{kullanici.AdSoyad} kullanıcısının yönetici yetkisi alındı.");
    }

    private Task<string?> AdminRolIdAsync() =>
        _db.Roles.Where(r => r.Name == Roller.Admin).Select(r => r.Id).FirstOrDefaultAsync();

    // ---------- İletişim mesajları ----------

    public async Task<SayfaliListe<IletisimMesaji>> MesajlariListeleAsync(MesajFiltresi filtre, int sayfa)
    {
        var sorgu = _db.IletisimMesajlari.AsNoTracking();
        sorgu = filtre switch
        {
            MesajFiltresi.Okunmamis => sorgu.Where(m => !m.OkunduMu),
            MesajFiltresi.Okunmus => sorgu.Where(m => m.OkunduMu),
            _ => sorgu
        };

        var toplam = await sorgu.CountAsync();
        var boyut = YonetimKurallari.MesajSayfaBoyutu;
        var gecerliSayfa = SayfaliListe<IletisimMesaji>.GecerliSayfa(sayfa, boyut, toplam);

        var ogeler = await sorgu
            .OrderByDescending(m => m.Tarih).ThenByDescending(m => m.Id)
            .Skip((gecerliSayfa - 1) * boyut).Take(boyut)
            .ToListAsync();

        return new SayfaliListe<IletisimMesaji>(ogeler, gecerliSayfa, boyut, toplam);
    }

    public async Task<bool> MesajOkunduAyarlaAsync(int id, bool okundu)
    {
        var guncellenen = await _db.IletisimMesajlari
            .Where(m => m.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.OkunduMu, okundu));
        return guncellenen > 0;
    }

    public async Task<bool> MesajSilAsync(int id)
    {
        return await _db.IletisimMesajlari.Where(m => m.Id == id).ExecuteDeleteAsync() > 0;
    }

    public Task<int> OkunmamisMesajSayisiAsync() => _db.IletisimMesajlari.CountAsync(m => !m.OkunduMu);

    // ---------- SSS ----------

    public Task<List<SikcaSorulanSoru>> SorulariListeleAsync()
    {
        // Sıkça Sorulan Sorular sayfasındaki sırayla aynı
        return _db.SikcaSorulanSorular.AsNoTracking()
            .OrderBy(s => s.Sira).ThenBy(s => s.Id)
            .ToListAsync();
    }

    public Task<SikcaSorulanSoru?> SoruGetirAsync(int id) =>
        _db.SikcaSorulanSorular.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);

    // Yeni soru formunda önerilen sıra: listenin sonu
    public async Task<int> SonrakiSiraAsync() =>
        (await _db.SikcaSorulanSorular.MaxAsync(s => (int?)s.Sira) ?? 0) + 1;

    public async Task<int> SoruEkleAsync(SoruFormu form)
    {
        var soru = new SikcaSorulanSoru
        {
            Soru = form.Soru.Trim(),
            Cevap = form.Cevap.Trim(),
            Sira = form.Sira ?? await SonrakiSiraAsync()
        };
        _db.SikcaSorulanSorular.Add(soru);
        await _db.SaveChangesAsync();
        return soru.Id;
    }

    public async Task<bool> SoruGuncelleAsync(int id, SoruFormu form)
    {
        var soru = await _db.SikcaSorulanSorular.FirstOrDefaultAsync(s => s.Id == id);
        if (soru is null) return false;

        soru.Soru = form.Soru.Trim();
        soru.Cevap = form.Cevap.Trim();
        soru.Sira = form.Sira ?? soru.Sira;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SoruSilAsync(int id)
    {
        return await _db.SikcaSorulanSorular.Where(s => s.Id == id).ExecuteDeleteAsync() > 0;
    }
}
