namespace DijitalAjanda.Web.Services;

public record GorselKayitSonucu(string? Yol, string? Hata)
{
    public bool Basarili => Yol is not null;
}

// Yüklenen görsellerin diskte (wwwroot/uploads/stickerlar) saklanması
public interface IGorselDeposu
{
    // Dosyayı doğrular ve rastgele bir adla kaydeder. Başarılıysa sayfada kullanılacak yol döner
    // ("/uploads/stickerlar/3f2a...png"), değilse Türkçe hata mesajı.
    Task<GorselKayitSonucu> KaydetAsync(IFormFile dosya, CancellationToken iptal = default);

    // Yalnızca bu deponun ürettiği biçimdeki yolları siler; başka her yol yok sayılır
    void Sil(string yol);
}
