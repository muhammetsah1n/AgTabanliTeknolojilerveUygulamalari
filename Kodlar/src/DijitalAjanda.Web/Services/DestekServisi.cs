using DijitalAjanda.Web.Data;
using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Destek;
using Microsoft.EntityFrameworkCore;

namespace DijitalAjanda.Web.Services;

public class DestekServisi : IDestekServisi
{
    private readonly AjandaDbContext _db;

    public DestekServisi(AjandaDbContext db)
    {
        _db = db;
    }

    public Task<List<SikcaSorulanSoru>> SorulariGetirAsync()
    {
        return _db.SikcaSorulanSorular.AsNoTracking()
            .OrderBy(s => s.Sira).ThenBy(s => s.Id)
            .ToListAsync();
    }

    public async Task MesajKaydetAsync(IletisimFormu form)
    {
        _db.IletisimMesajlari.Add(new IletisimMesaji
        {
            AdSoyad = form.AdSoyad.Trim(),
            Email = form.Email.Trim(),
            Konu = form.Konu,
            Mesaj = form.Mesaj.Trim(),
            Tarih = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
