using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Destek;

namespace DijitalAjanda.Web.Services;

// Sıkça sorulan sorular ve Bize ulaşın mesajları
public interface IDestekServisi
{
    Task<List<SikcaSorulanSoru>> SorulariGetirAsync();

    Task MesajKaydetAsync(IletisimFormu form);
}
