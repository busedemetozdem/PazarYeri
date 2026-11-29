using System.ComponentModel.DataAnnotations;
using PazarYeri.Altyapi;
using PazarYeri.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PazarYeri.ViewModels;

// ---------- Hesap ----------

public class GirisVM
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = "";

    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }

    public string? ReturnUrl { get; set; }
}

public class KayitVM : IValidatableObject
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "En fazla 100 karakter.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = "";

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [StringLength(150)]
    [Remote("EmailKontrol", "Hesap", ErrorMessage = "Bu e-posta zaten kayıtlı.")] // AJAX ile anlık kontrol
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalı.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = "";

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre (tekrar)")]
    public string SifreTekrar { get; set; } = "";

    [Display(Name = "Hesap türü")]
    public string HesapTuru { get; set; } = RolAdlari.Tuketici;

    [StringLength(150)]
    [Display(Name = "Mağaza adı")]
    public string? MagazaAdi { get; set; }

    [StringLength(1000)]
    [Display(Name = "Mağaza açıklaması")]
    public string? MagazaAciklama { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (HesapTuru != RolAdlari.Tuketici && HesapTuru != RolAdlari.Uretici)
            yield return new ValidationResult("Geçersiz hesap türü.", [nameof(HesapTuru)]);

        if (HesapTuru == RolAdlari.Uretici && string.IsNullOrWhiteSpace(MagazaAdi))
            yield return new ValidationResult("Satıcı hesabı için mağaza adı zorunludur.", [nameof(MagazaAdi)]);
    }
}

// ---------- Vitrin ----------

public class VitrinVM
{
    public List<Urunler> Urunler { get; set; } = [];
    public List<Kategoriler> Kategoriler { get; set; } = [];
    public List<Markalar> Markalar { get; set; } = [];
    public HashSet<int> FavoriIdleri { get; set; } = [];
    public int? KategoriId { get; set; }
    public int? MarkaId { get; set; }
    public string? Q { get; set; }
    public string? Sirala { get; set; }
}

public class UrunDetayVM
{
    public Urunler Urun { get; set; } = null!;
    public bool FavorideMi { get; set; }
    public bool YorumYapabilir { get; set; }
    public double OrtalamaPuan { get; set; }
}

// ---------- Tüketici ----------

public class AdresVM
{
    public int AdresId { get; set; }

    [StringLength(50)]
    [Display(Name = "Adres başlığı")]
    public string? Baslik { get; set; }

    [Required(ErrorMessage = "İl zorunludur.")]
    [StringLength(50)]
    [Display(Name = "İl")]
    public string Il { get; set; } = "";

    [Required(ErrorMessage = "İlçe zorunludur.")]
    [StringLength(50)]
    [Display(Name = "İlçe")]
    public string Ilce { get; set; } = "";

    [Required(ErrorMessage = "Açık adres zorunludur.")]
    [StringLength(300)]
    [Display(Name = "Açık adres")]
    public string AcikAdres { get; set; } = "";
}

public class OdemeVM
{
    public List<SepetUrunleri> Sepet { get; set; } = [];
    public List<Adresler> Adresler { get; set; } = [];

    [Required(ErrorMessage = "Teslimat adresi seçin.")]
    [Display(Name = "Teslimat adresi")]
    public int? AdresId { get; set; }

    public decimal Toplam => Sepet.Sum(s => s.Adet * s.Urun.Fiyat);
}

public class YorumVM
{
    public int UrunId { get; set; }

    [Range(1, 5, ErrorMessage = "Puan 1 ile 5 arasında olmalı.")]
    public int Puan { get; set; }

    [StringLength(1000)]
    public string? Metin { get; set; }
}

// ---------- Üretici ----------

public class UrunFormVM
{
    public int UrunId { get; set; }

    [Required(ErrorMessage = "Ürün adı zorunludur.")]
    [StringLength(200)]
    [Display(Name = "Ürün adı")]
    public string Ad { get; set; } = "";

    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "Fiyat zorunludur.")]
    [Range(0.01, 10_000_000, ErrorMessage = "Fiyat 0'dan büyük olmalı.")]
    [Display(Name = "Fiyat (TL)")]
    public decimal? Fiyat { get; set; }

    [Required(ErrorMessage = "Stok zorunludur.")]
    [Range(0, 1_000_000, ErrorMessage = "Stok negatif olamaz.")]
    [Display(Name = "Stok")]
    public int? Stok { get; set; }

    [Required(ErrorMessage = "Kategori seçin.")]
    [Display(Name = "Kategori")]
    public int? KategoriId { get; set; }

    [Required(ErrorMessage = "Marka seçin.")]
    [Display(Name = "Marka")]
    public int? MarkaId { get; set; }

    [Display(Name = "Satışta")]
    public bool AktifMi { get; set; } = true;

    [Display(Name = "Görseller")]
    public List<IFormFile> YeniGorseller { get; set; } = [];

    public List<UrunGorselleri> MevcutGorseller { get; set; } = [];
    public IEnumerable<SelectListItem> KategoriListesi { get; set; } = [];
    public IEnumerable<SelectListItem> MarkaListesi { get; set; } = [];
}

public class MagazaVM
{
    [Required(ErrorMessage = "Mağaza adı zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Mağaza adı")]
    public string MagazaAdi { get; set; } = "";

    [StringLength(1000)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    public bool OnayliMi { get; set; }
}

public class UreticiPanelVM
{
    public Ureticiler Magaza { get; set; } = null!;
    public int UrunSayisi { get; set; }
    public int BekleyenSiparis { get; set; }
    public int ToplamSatisAdedi { get; set; }
    public decimal Ciro { get; set; }
    public List<SiparisDetaylari> SonSiparisler { get; set; } = [];
}

// ---------- Admin ----------

public class KategoriVM
{
    public int KategoriId { get; set; }

    [Required(ErrorMessage = "Kategori adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Kategori adı")]
    public string Ad { get; set; } = "";

    [Display(Name = "Üst kategori")]
    public int? UstKategoriId { get; set; }

    public IEnumerable<SelectListItem> UstKategoriListesi { get; set; } = [];
}

public class MarkaVM
{
    public int MarkaId { get; set; }

    [Required(ErrorMessage = "Marka adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Marka adı")]
    public string Ad { get; set; } = "";
}

public class AdminPanelVM
{
    public int KullaniciSayisi { get; set; }
    public int TuketiciSayisi { get; set; }
    public int UreticiSayisi { get; set; }
    public int OnayBekleyen { get; set; }
    public int UrunSayisi { get; set; }
    public int SiparisSayisi { get; set; }
    public decimal ToplamCiro { get; set; }
    public List<Siparisler> SonSiparisler { get; set; } = [];
}
