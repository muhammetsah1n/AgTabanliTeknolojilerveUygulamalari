namespace DijitalAjanda.Web.Models.Entities;

public enum EtkinlikTuru
{
    Etkinlik = 0,
    Randevu = 1,
    Toplanti = 2,
    Gorev = 3,
    DogumGunu = 4,
    Yemek = 5,
    Alisveris = 6,

    // Kullanıcının kendi yazdığı tür; adı Etkinlik.OzelTur alanında
    Ozel = 7
}

public enum KitapTuru
{
    Kitap = 0,
    Film = 1
}

public enum MesajKonusu
{
    Oneri = 0,
    Hata = 1,
    Diger = 2
}

// Stickerın yapıştırıldığı Bugün görünümü; her görünümün kendi stickerları vardır
public enum StickerGorunumu
{
    Gun = 0,
    Hafta = 1,
    Ay = 2
}

public enum Tema
{
    Sistem = 0,
    Acik = 1,
    Koyu = 2
}
