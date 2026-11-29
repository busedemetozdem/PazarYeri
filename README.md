# PazarYeri — Çok Satıcılı E-Ticaret Platformu

BLM5227 Web Programlama Projesi. Trendyol benzeri bir pazaryeri: satıcılar (üretici) mağaza açıp ürün satar, müşteriler (tüketici) alışveriş yapar, admin sistemi yönetir.

**Teknolojiler:** ASP.NET Core MVC (.NET 10) · Entity Framework Core 10 (**Database First**) · SQLite · Bootstrap 5 · jQuery / AJAX

---

## Çalıştırma

Gerekenler: .NET 10 SDK (Windows'ta Visual Studio 2026 ile birlikte gelir).

```bash
cd PazarYeri
dotnet run
```

Tarayıcıda şu adrese gidin: **http://pazaryeri.localhost:5080**

`*.localhost` adresleri her zaman kendi bilgisayarınıza yönlenir; hosts dosyası veya yönetici izni gerekmez. Chrome, Edge, Safari ve Firefox'ta çalışır. Adres `Properties/launchSettings.json` dosyasında tanımlıdır. Visual Studio'da `PazarYeri.csproj` dosyasını açıp ▶ ile de çalıştırabilirsiniz.

### Windows + Visual Studio

1. GitHub Desktop → *File → Clone repository* → **busedemetozdem/PazarYeri** ile projeyi indirin (ya da https://github.com/busedemetozdem/PazarYeri → *Code → Download ZIP*).
2. **Visual Studio 2026**'yı açın → *Open a project or solution* → `PazarYeri.csproj` dosyasını seçin.
   (Proje .NET 10 kullanır; Visual Studio 2022 .NET 10'u açamaz.)
3. Üstteki yeşil ▶ düğmesinin yanında **http** profilini seçip ▶'e basın.
4. Tarayıcı **http://pazaryeri.localhost:5080** adresiyle kendiliğinden açılır.

NuGet paketleri ilk açılışta otomatik iner (internet gerekir). Hata olursa: *Tools → NuGet Package Manager → Package Manager Console* → `dotnet restore`.

İlk açılışta veritabanı boşsa demo kullanıcılar, ürünler ve örnek bir sipariş otomatik eklenir.

### Demo hesaplar

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | admin@pazaryeri.test | Admin123! |
| Satıcı (onaylı) | satici@pazaryeri.test | Satici123! |
| Satıcı (onaylı) | moda@pazaryeri.test | Satici123! |
| Satıcı (**onay bekliyor**) | yenisatici@pazaryeri.test | Satici123! |
| Müşteri | musteri@pazaryeri.test | Musteri123! |

### Veritabanını sıfırlamak

`PazarYeri.db` dosyasını silip SQL script'ini yeniden çalıştırın:

```bash
sqlite3 PazarYeri.db < Database/PazarYeriDB_SQLite.sql
```

Windows'ta aynı işlem DB Browser for SQLite ile yapılabilir: *New Database → PazarYeri.db → Execute SQL* sekmesine script'i yapıştırıp çalıştırın.

---

## Database First

1. Tablolar önce SQL ile oluşturuldu: [`Database/PazarYeriDB_SQLite.sql`](Database/PazarYeriDB_SQLite.sql) (13 tablo + başlangıç verileri)
2. Modeller veritabanından EF ile **üretildi** (Code First kullanılmadı):

```bash
dotnet ef dbcontext scaffold "Data Source=PazarYeri.db" Microsoft.EntityFrameworkCore.Sqlite -o Models -c PazarYeriContext --context-dir Data --no-onconfiguring
```

`Models/*.cs` ve `Data/PazarYeriContext.cs` dosyaları bu komutun çıktısıdır, elle değiştirilmedi. Form doğrulamaları ayrı ViewModel'lerdedir (`ViewModels/`).

**Tablolar:** Roller, Kullanicilar, Ureticiler, Kategoriler (alt-üst ilişkili), Markalar, Urunler, UrunGorselleri, Adresler, SepetUrunleri, Siparisler, SiparisDetaylari, Favoriler, Yorumlar

---

## Roller ve modüller

### Tüketici (Müşteri)
- Ürünleri listeleme, kategori / marka filtreleme, fiyat ve puana göre sıralama
- Ürün detayı, çoklu görsel galerisi
- Sepet: ekle, adet değiştir, çıkar (hepsi AJAX)
- Adres CRUD, sipariş verme (stok düşer), siparişlerim, hazırlanan ürünü iptal etme
- Favoriler (kalp ikonu, AJAX), ürün puanlama ve yorum (AJAX)

### Üretici (Satıcı)
- Kayıt olurken mağaza açar; **admin onayından sonra** ürün ekleyebilir
- Özet paneli (ürün sayısı, bekleyen sipariş, satış adedi, ciro)
- Ürün CRUD + çoklu görsel yükleme, ana görsel seçme, görsel silme (AJAX)
- Gelen siparişler: her satıcı sadece kendi ürünlerinin satırlarını görür, kargo durumunu günceller (AJAX)
- Mağaza bilgilerini düzenleme

### Admin
- Genel istatistikler
- Satıcı onaylama / onay kaldırma (AJAX)
- Kullanıcıları aktif / pasif yapma (AJAX). Pasif yapılan kullanıcının açık oturumu da hemen kapanır.
- Kategori CRUD (alt kategori destekli), Marka CRUD
- Tüm siparişleri görüntüleme

---

## Ödev gereksinimleri → projede karşılığı

| Gereksinim | Nerede |
|---|---|
| MVC yapısı | `Controllers/`, `Views/`, `Models/` + `Areas/Admin`, `Areas/Uretici` |
| ASP.NET Core MVC | .NET 10 |
| Template / Bootstrap | Bootstrap 5.3 + Bootstrap Icons, `Views/Shared/_Layout.cshtml` |
| Login ve kayıt sayfaları | `HesapController` → `Giris`, `Kayit` |
| CRUD işlemleri | Ürün (satıcı), Kategori, Marka (admin), Adres (müşteri), Sepet |
| Database First (Code First değil) | `Database/PazarYeriDB_SQLite.sql` → `dotnet ef dbcontext scaffold` |
| JavaScript, DOM, jQuery, AJAX | `wwwroot/js/site.js` + sayfa script'leri. Örnekler: canlı arama, sayfa yenilenmeden filtreleme, sepet işlemleri, favori, yorum ekleme, e-posta kontrolü (Remote validation), kargo durumu, satıcı onayı, görsel önizleme, şifre gücü göstergesi |
| Authentication | Cookie authentication, şifreler `PasswordHasher` ile hash'lenir |
| Authorization (**policy**) | `Program.cs` → `AdminPolicy`, `UreticiPolicy`, `OnayliUreticiPolicy`, `TuketiciPolicy`. `OnayliUreticiPolicy` özel bir `IAuthorizationHandler` ile satıcının onaylı olup olmadığını veritabanından kontrol eder (`Altyapi/Yetkilendirme.cs`) |
| Yetkisiz erişim engeli | Yetkisi olmayan kullanıcı `/Hesap/YetkisizErisim` sayfasına yönlendirilir. Satıcı başka satıcının ürününü açamaz (404), tüm POST işlemleri anti-forgery token ister |
| Üretici – Tüketici – Admin | Üç rol, üç ayrı modül (yukarıda) |

---

## Klasör yapısı

```
PazarYeri/
├── Altyapi/             Rol/policy sabitleri, yetkilendirme handler'ı, yardımcılar
├── Areas/
│   ├── Admin/           Admin paneli (controller + view)
│   └── Uretici/         Satıcı paneli (controller + view)
├── Controllers/         Vitrin, Hesap, Sepet, Sipariş, Adres, Favori, Yorum
├── Data/                PazarYeriContext (scaffold) + VeriTohumu (demo veriler)
├── Database/            PazarYeriDB_SQLite.sql
├── Models/              Veritabanından üretilen entity sınıfları
├── ViewComponents/      Kategori menüsü
├── ViewModels/          Form modelleri ve doğrulamalar
├── Views/
├── wwwroot/             css, js, kütüphaneler, yüklenen görseller
└── PazarYeri.db         SQLite veritabanı
```
