using System.Net;
using PazarYeri.Altyapi;
using PazarYeri.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace PazarYeri.Data;

/// <summary>
/// Uygulama ilk açıldığında demo kullanıcıları, ürünleri ve bir örnek siparişi ekler.
/// Tablolar ve başlangıç verileri (roller, kategoriler, markalar) Database/PazarYeriDB_SQLite.sql içindedir;
/// burada yalnızca şifreleri hash'lenmesi gereken kullanıcılar ve demo içerik eklenir.
/// Giriş bilgileri README.md dosyasındadır.
/// </summary>
public static class VeriTohumu
{
    public static async Task YukleAsync(PazarYeriContext db, string webRoot)
    {
        if (await db.Kullanicilars.AnyAsync()) return;

        var hasher = new PasswordHasher<Kullanicilar>();
        var roller = await db.Rollers.ToDictionaryAsync(r => r.Ad, r => r.RolId);

        Kullanicilar Kullanici(string ad, string email, string sifre, string rol)
        {
            var k = new Kullanicilar
            {
                AdSoyad = ad, Email = email, RolId = roller[rol],
                AktifMi = true, KayitTarihi = DateTime.Now
            };
            k.SifreHash = hasher.HashPassword(k, sifre);
            return k;
        }

        var admin = Kullanici("Site Yöneticisi", "admin@pazaryeri.test", "Admin123!", RolAdlari.Admin);
        var satici1 = Kullanici("Ali Teknoloji", "satici@pazaryeri.test", "Satici123!", RolAdlari.Uretici);
        var satici2 = Kullanici("Ayşe Moda", "moda@pazaryeri.test", "Satici123!", RolAdlari.Uretici);
        var satici3 = Kullanici("Mehmet Yeni", "yenisatici@pazaryeri.test", "Satici123!", RolAdlari.Uretici);
        var musteri = Kullanici("Zeynep Müşteri", "musteri@pazaryeri.test", "Musteri123!", RolAdlari.Tuketici);
        db.Kullanicilars.AddRange(admin, satici1, satici2, satici3, musteri);

        var magaza1 = new Ureticiler { Kullanici = satici1, MagazaAdi = "Teknoloji Dünyası", Aciklama = "Telefon ve ev elektroniği", OnayliMi = true };
        var magaza2 = new Ureticiler { Kullanici = satici2, MagazaAdi = "Moda Butik", Aciklama = "Kadın giyimde yeni sezon", OnayliMi = true };
        var magaza3 = new Ureticiler { Kullanici = satici3, MagazaAdi = "Yeni Mağaza", Aciklama = "Admin onayı bekliyor", OnayliMi = false };
        db.Ureticilers.AddRange(magaza1, magaza2, magaza3);

        var kat = await db.Kategorilers.ToDictionaryAsync(k => k.Ad, k => k.KategoriId);
        var marka = await db.Markalars.ToDictionaryAsync(m => m.Ad, m => m.MarkaId);

        var renkler = new Dictionary<string, (string, string)>
        {
            ["Telefon"] = ("#4f46e5", "#06b6d4"),
            ["Kadın Giyim"] = ("#db2777", "#f97316"),
            ["Mutfak"] = ("#059669", "#84cc16"),
        };

        var urunler = new List<Urunler>();
        void Urun(Ureticiler m, string kategori, string markaAd, string ad, decimal fiyat, int stok, string aciklama)
        {
            var u = new Urunler
            {
                Uretici = m, KategoriId = kat[kategori], MarkaId = marka[markaAd],
                Ad = ad, Fiyat = fiyat, Stok = stok, Aciklama = aciklama,
                AktifMi = true, EklenmeTarihi = DateTime.Now.AddMinutes(-urunler.Count)
            };
            var url = DemoGorsel(webRoot, urunler.Count + 1, $"{markaAd} {ad}", renkler[kategori]);
            u.UrunGorselleris.Add(new UrunGorselleri { Url = url, AnaGorselMi = true });
            urunler.Add(u);
        }

        Urun(magaza1, "Telefon", "Samsung", "Galaxy S25 256 GB", 42999.00m, 25, "6,2 inç ekran, 50 MP kamera, 256 GB depolama.");
        Urun(magaza1, "Telefon", "Samsung", "Galaxy A56 128 GB", 18499.00m, 40, "Uzun pil ömrü, 120 Hz ekran.");
        Urun(magaza1, "Telefon", "Apple", "iPhone 17 128 GB", 64999.00m, 15, "A19 çip, 48 MP kamera sistemi.");
        Urun(magaza1, "Telefon", "Apple", "iPhone 16e 128 GB", 39999.00m, 20, "Uygun fiyatlı iPhone, güçlü performans.");
        Urun(magaza1, "Mutfak", "Karaca", "Hatır Türk Kahvesi Makinesi", 2799.90m, 30, "Köpüklü Türk kahvesi, 4 fincan kapasite.");
        Urun(magaza1, "Mutfak", "Karaca", "Emaye Tencere Seti 7 Parça", 4599.00m, 12, "Her türlü ocakta kullanılabilir.");
        Urun(magaza1, "Mutfak", "Karaca", "Çelik Çaydanlık", 1249.50m, 50, "Paslanmaz çelik, 2,1 L demlik.");
        Urun(magaza2, "Kadın Giyim", "Koton", "Çiçekli Midi Elbise", 899.99m, 60, "Viskon kumaş, yazlık midi boy.");
        Urun(magaza2, "Kadın Giyim", "Koton", "Oversize Keten Gömlek", 749.99m, 45, "Nefes alan keten karışımlı kumaş.");
        Urun(magaza2, "Kadın Giyim", "Koton", "Yüksek Bel Mom Jean", 999.99m, 35, "Yüksek bel, rahat kalıp.");
        Urun(magaza2, "Kadın Giyim", "Koton", "Basic Triko Kazak", 649.99m, 0, "Yumuşak dokulu triko (stokta yok örneği).");
        db.Urunlers.AddRange(urunler);

        var adres = new Adresler { Kullanici = musteri, Baslik = "Ev", Il = "İstanbul", Ilce = "Beşiktaş", AcikAdres = "Yıldız Mah. Barbaros Bulv. No:1 D:5" };
        db.Adreslers.Add(adres);

        var siparis = new Siparisler { Kullanici = musteri, Adres = adres, SiparisTarihi = DateTime.Now.AddDays(-2) };
        siparis.SiparisDetaylaris.Add(new SiparisDetaylari { Urun = urunler[4], Adet = 1, BirimFiyat = urunler[4].Fiyat, Durum = SiparisDurumlari.KargoyaVerildi });
        siparis.SiparisDetaylaris.Add(new SiparisDetaylari { Urun = urunler[7], Adet = 2, BirimFiyat = urunler[7].Fiyat, Durum = SiparisDurumlari.Hazirlaniyor });
        siparis.ToplamTutar = siparis.SiparisDetaylaris.Sum(d => d.Adet * d.BirimFiyat);
        db.Siparislers.Add(siparis);

        db.Yorumlars.Add(new Yorumlar { Urun = urunler[4], Kullanici = musteri, Puan = 5, Metin = "Kahvesi çok köpüklü, çok memnunum!", Tarih = DateTime.Now.AddDays(-1) });
        db.Favorilers.Add(new Favoriler { Urun = urunler[2], Kullanici = musteri, EklenmeTarihi = DateTime.Now });

        await db.SaveChangesAsync();
    }

    /// <summary>Demo ürünler için wwwroot/uploads/urunler altına basit bir SVG görsel üretir.</summary>
    private static string DemoGorsel(string webRoot, int no, string ad, (string bas, string son) renk)
    {
        var dosya = $"demo-{no}.svg";
        var yol = Path.Combine(webRoot, "uploads", "urunler", dosya);
        Directory.CreateDirectory(Path.GetDirectoryName(yol)!);

        var kelimeler = ad.Split(' ');
        var satir1 = WebUtility.HtmlEncode(string.Join(' ', kelimeler.Take(2)));
        var satir2 = WebUtility.HtmlEncode(string.Join(' ', kelimeler.Skip(2)));
        var svg = $"""
            <svg xmlns="http://www.w3.org/2000/svg" width="600" height="600" viewBox="0 0 600 600">
              <defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1">
                <stop offset="0" stop-color="{renk.bas}"/><stop offset="1" stop-color="{renk.son}"/>
              </linearGradient></defs>
              <rect width="600" height="600" fill="url(#g)"/>
              <circle cx="300" cy="230" r="90" fill="#ffffff" fill-opacity="0.25"/>
              <text x="300" y="400" font-family="Helvetica, Arial, sans-serif" font-size="40" font-weight="700" fill="#fff" text-anchor="middle">{satir1}</text>
              <text x="300" y="455" font-family="Helvetica, Arial, sans-serif" font-size="30" fill="#fff" fill-opacity="0.9" text-anchor="middle">{satir2}</text>
            </svg>
            """;
        File.WriteAllText(yol, svg);
        return $"/uploads/urunler/{dosya}";
    }
}
