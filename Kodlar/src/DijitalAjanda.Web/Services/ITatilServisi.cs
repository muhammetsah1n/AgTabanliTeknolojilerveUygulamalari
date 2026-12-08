namespace DijitalAjanda.Web.Services;

public interface ITatilServisi
{
    // İki tarih arasındaki (ikisi de dahil) resmi tatiller: tarih → ad.
    // Aralık yıl değiştirebilir (ör. 28 Aralık – 3 Ocak); her yıl ayrı istenir ve önbelleğe alınır.
    Task<IReadOnlyDictionary<DateOnly, string>> TatilleriGetirAsync(DateOnly ilk, DateOnly son);
}
