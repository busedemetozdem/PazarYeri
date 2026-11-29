using PazarYeri.Altyapi;
using PazarYeri.Data;
using PazarYeri.Models;
using PazarYeri.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace PazarYeri.Areas.Uretici.Controllers;

/// <summary>Üretici area'sındaki controller'ların ortak tabanı: giriş yapan satıcının mağazasını bulur.</summary>
[Area("Uretici")]
public abstract class UreticiTabanController(PazarYeriContext db) : Controller
{
    protected readonly PazarYeriContext Db = db;

    protected async Task<Ureticiler> MagazaAsync()
    {
        var kid = User.KullaniciId()!.Value;
        return await Db.Ureticilers.SingleAsync(u => u.KullaniciId == kid);
    }
}

[Authorize(Policy = Politikalar.Uretici)]
public class PanelController(PazarYeriContext db) : UreticiTabanController(db)
{
    public async Task<IActionResult> Index()
    {
        var magaza = await MagazaAsync();
        var satirlar = await Db.SiparisDetaylaris
            .Include(d => d.Urun)
            .Include(d => d.Siparis).ThenInclude(s => s.Kullanici)
            .Where(d => d.Urun.UreticiId == magaza.UreticiId)
            .OrderByDescending(d => d.Siparis.SiparisTarihi)
            .ToListAsync();

        var gecerli = satirlar.Where(d => d.Durum != SiparisDurumlari.IptalEdildi).ToList();
        return View(new UreticiPanelVM
        {
            Magaza = magaza,
            UrunSayisi = await Db.Urunlers.CountAsync(u => u.UreticiId == magaza.UreticiId),
            BekleyenSiparis = satirlar.Count(d => d.Durum == SiparisDurumlari.Hazirlaniyor),
            ToplamSatisAdedi = gecerli.Sum(d => d.Adet),
            Ciro = gecerli.Sum(d => d.Adet * d.BirimFiyat),
            SonSiparisler = satirlar.Take(5).ToList()
        });
    }
}

[Authorize(Policy = Politikalar.Uretici)]
public class MagazaController(PazarYeriContext db) : UreticiTabanController(db)
{
    [HttpGet]
    public async Task<IActionResult> Duzenle()
    {
        var m = await MagazaAsync();
        return View(new MagazaVM { MagazaAdi = m.MagazaAdi, Aciklama = m.Aciklama, OnayliMi = m.OnayliMi });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(MagazaVM vm)
    {
        var m = await MagazaAsync();
        vm.OnayliMi = m.OnayliMi;
        if (!ModelState.IsValid) return View(vm);

        m.MagazaAdi = vm.MagazaAdi.Trim();
        m.Aciklama = vm.Aciklama;
        await Db.SaveChangesAsync();
        TempData["Basari"] = "Mağaza bilgileri güncellendi.";
        return RedirectToAction("Index", "Panel");
    }
}

/// <summary>Satıcının kendi ürünleri: CRUD + görsel yükleme. Sadece admin onaylı satıcılar erişebilir.</summary>
[Authorize(Policy = Politikalar.OnayliUretici)]
public class UrunController(PazarYeriContext db, IWebHostEnvironment env) : UreticiTabanController(db)
{
    private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp", ".gif"];
    private const long MaksBoyut = 5 * 1024 * 1024;

    public async Task<IActionResult> Index(string? q)
    {
        var magaza = await MagazaAsync();
        var sorgu = Db.Urunlers
            .Include(u => u.Kategori).Include(u => u.Marka).Include(u => u.UrunGorselleris)
            .Where(u => u.UreticiId == magaza.UreticiId);
        if (!string.IsNullOrWhiteSpace(q))
            sorgu = sorgu.Where(u => EF.Functions.Like(u.Ad, $"%{q.Trim()}%"));

        ViewBag.Q = q;
        return View(await sorgu.OrderByDescending(u => u.EklenmeTarihi).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Ekle() => View("Form", await ListeleriDoldurAsync(new UrunFormVM()));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(UrunFormVM vm)
    {
        GorselleriDogrula(vm);
        if (!ModelState.IsValid) return View("Form", await ListeleriDoldurAsync(vm));

        var magaza = await MagazaAsync();
        var urun = new Urunler
        {
            UreticiId = magaza.UreticiId,
            Ad = vm.Ad.Trim(),
            Aciklama = vm.Aciklama,
            Fiyat = vm.Fiyat!.Value,
            Stok = vm.Stok!.Value,
            KategoriId = vm.KategoriId!.Value,
            MarkaId = vm.MarkaId!.Value,
            AktifMi = true,
            EklenmeTarihi = DateTime.Now
        };
        Db.Urunlers.Add(urun);
        await Db.SaveChangesAsync();

        // Not: AktifMi kolonunun veritabanı varsayılanı 1 olduğu için "pasif" seçimi kayıttan sonra uygulanır
        if (!vm.AktifMi) urun.AktifMi = false;
        await GorselleriKaydetAsync(urun, vm.YeniGorseller);
        await Db.SaveChangesAsync();

        TempData["Basari"] = $"\"{urun.Ad}\" eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var urun = await KendiUrunuAsync(id);
        if (urun is null) return NotFound();

        var vm = new UrunFormVM
        {
            UrunId = urun.UrunId, Ad = urun.Ad, Aciklama = urun.Aciklama, Fiyat = urun.Fiyat,
            Stok = urun.Stok, KategoriId = urun.KategoriId, MarkaId = urun.MarkaId, AktifMi = urun.AktifMi,
            MevcutGorseller = urun.UrunGorselleris.OrderByDescending(g => g.AnaGorselMi).ToList()
        };
        return View("Form", await ListeleriDoldurAsync(vm));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, UrunFormVM vm)
    {
        var urun = await KendiUrunuAsync(id);
        if (urun is null) return NotFound();

        GorselleriDogrula(vm);
        if (!ModelState.IsValid)
        {
            vm.UrunId = id;
            vm.MevcutGorseller = urun.UrunGorselleris.OrderByDescending(g => g.AnaGorselMi).ToList();
            return View("Form", await ListeleriDoldurAsync(vm));
        }

        urun.Ad = vm.Ad.Trim();
        urun.Aciklama = vm.Aciklama;
        urun.Fiyat = vm.Fiyat!.Value;
        urun.Stok = vm.Stok!.Value;
        urun.KategoriId = vm.KategoriId!.Value;
        urun.MarkaId = vm.MarkaId!.Value;
        urun.AktifMi = vm.AktifMi;
        await GorselleriKaydetAsync(urun, vm.YeniGorseller);
        await Db.SaveChangesAsync();

        TempData["Basari"] = $"\"{urun.Ad}\" güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var urun = await KendiUrunuAsync(id);
        if (urun is null) return NotFound();

        if (await Db.SiparisDetaylaris.AnyAsync(d => d.UrunId == id))
        {
            // Siparişlerde geçen ürün silinmez, satıştan kaldırılır (sipariş geçmişi bozulmasın)
            urun.AktifMi = false;
            await Db.SaveChangesAsync();
            TempData["Bilgi"] = $"\"{urun.Ad}\" siparişlerde geçtiği için silinmedi, satıştan kaldırıldı.";
            return RedirectToAction(nameof(Index));
        }

        Db.Favorilers.RemoveRange(Db.Favorilers.Where(f => f.UrunId == id));
        Db.SepetUrunleris.RemoveRange(Db.SepetUrunleris.Where(s => s.UrunId == id));
        Db.Yorumlars.RemoveRange(Db.Yorumlars.Where(y => y.UrunId == id));
        foreach (var g in urun.UrunGorselleris) DosyaSil(g.Url);
        Db.UrunGorselleris.RemoveRange(urun.UrunGorselleris);
        Db.Urunlers.Remove(urun);
        await Db.SaveChangesAsync();

        TempData["Basari"] = $"\"{urun.Ad}\" silindi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Ürün düzenleme sayfasında bir görseli siler (AJAX).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GorselSil(int id)
    {
        var magaza = await MagazaAsync();
        var gorsel = await Db.UrunGorselleris.Include(g => g.Urun)
            .FirstOrDefaultAsync(g => g.GorselId == id && g.Urun.UreticiId == magaza.UreticiId);
        if (gorsel is null) return Json(new { ok = false, mesaj = "Görsel bulunamadı." });

        var urunId = gorsel.UrunId;
        var anaydi = gorsel.AnaGorselMi;
        DosyaSil(gorsel.Url);
        Db.UrunGorselleris.Remove(gorsel);
        await Db.SaveChangesAsync();

        int? yeniAnaId = null;
        if (anaydi)
        {
            var yeniAna = await Db.UrunGorselleris.FirstOrDefaultAsync(g => g.UrunId == urunId);
            if (yeniAna is not null)
            {
                yeniAna.AnaGorselMi = true;
                await Db.SaveChangesAsync();
                yeniAnaId = yeniAna.GorselId;
            }
        }
        return Json(new { ok = true, yeniAnaId });
    }

    /// <summary>Seçilen görseli ürünün ana görseli yapar (AJAX).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AnaGorselYap(int id)
    {
        var magaza = await MagazaAsync();
        var gorsel = await Db.UrunGorselleris.Include(g => g.Urun)
            .FirstOrDefaultAsync(g => g.GorselId == id && g.Urun.UreticiId == magaza.UreticiId);
        if (gorsel is null) return Json(new { ok = false, mesaj = "Görsel bulunamadı." });

        var tumu = await Db.UrunGorselleris.Where(g => g.UrunId == gorsel.UrunId).ToListAsync();
        foreach (var g in tumu) g.AnaGorselMi = g.GorselId == id;
        await Db.SaveChangesAsync();
        return Json(new { ok = true });
    }

    // ----- yardımcılar -----

    private async Task<Urunler?> KendiUrunuAsync(int id)
    {
        var magaza = await MagazaAsync();
        return await Db.Urunlers.Include(u => u.UrunGorselleris)
            .FirstOrDefaultAsync(u => u.UrunId == id && u.UreticiId == magaza.UreticiId);
    }

    private async Task<UrunFormVM> ListeleriDoldurAsync(UrunFormVM vm)
    {
        var kategoriler = await Db.Kategorilers.Include(k => k.UstKategori).ToListAsync();
        vm.KategoriListesi = kategoriler
            .Select(k => new SelectListItem(k.UstKategori is null ? k.Ad : $"{k.UstKategori.Ad} › {k.Ad}", k.KategoriId.ToString()))
            .OrderBy(s => s.Text);
        vm.MarkaListesi = await Db.Markalars.OrderBy(m => m.Ad)
            .Select(m => new SelectListItem(m.Ad, m.MarkaId.ToString())).ToListAsync();
        return vm;
    }

    private void GorselleriDogrula(UrunFormVM vm)
    {
        foreach (var dosya in vm.YeniGorseller)
        {
            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
                ModelState.AddModelError(nameof(vm.YeniGorseller), $"{dosya.FileName}: sadece JPG, PNG, WEBP veya GIF yüklenebilir.");
            else if (dosya.Length > MaksBoyut)
                ModelState.AddModelError(nameof(vm.YeniGorseller), $"{dosya.FileName}: en fazla 5 MB olabilir.");
        }
    }

    private async Task GorselleriKaydetAsync(Urunler urun, List<IFormFile> dosyalar)
    {
        if (dosyalar.Count == 0) return;
        var klasor = Path.Combine(env.WebRootPath, "uploads", "urunler");
        Directory.CreateDirectory(klasor);

        var anaVar = urun.UrunGorselleris.Any(g => g.AnaGorselMi);
        foreach (var dosya in dosyalar)
        {
            var ad = $"{Guid.NewGuid():N}{Path.GetExtension(dosya.FileName).ToLowerInvariant()}";
            await using (var akis = System.IO.File.Create(Path.Combine(klasor, ad)))
                await dosya.CopyToAsync(akis);

            urun.UrunGorselleris.Add(new UrunGorselleri { Url = $"/uploads/urunler/{ad}", AnaGorselMi = !anaVar });
            anaVar = true;
        }
    }

    private void DosyaSil(string url)
    {
        if (!url.StartsWith("/uploads/")) return;
        var yol = Path.Combine(env.WebRootPath, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(yol)) System.IO.File.Delete(yol);
    }
}

/// <summary>Satıcıya gelen siparişler: her satıcı sadece kendi ürünlerinin satırlarını görür ve durumunu günceller.</summary>
[Authorize(Policy = Politikalar.OnayliUretici)]
public class SiparisController(PazarYeriContext db) : UreticiTabanController(db)
{
    public async Task<IActionResult> Index(string? durum)
    {
        var magaza = await MagazaAsync();
        var sorgu = Db.SiparisDetaylaris
            .Include(d => d.Urun).ThenInclude(u => u.UrunGorselleris)
            .Include(d => d.Siparis).ThenInclude(s => s.Kullanici)
            .Include(d => d.Siparis).ThenInclude(s => s.Adres)
            .Where(d => d.Urun.UreticiId == magaza.UreticiId);
        if (!string.IsNullOrEmpty(durum)) sorgu = sorgu.Where(d => d.Durum == durum);

        ViewBag.Durum = durum;
        return View(await sorgu.OrderByDescending(d => d.Siparis.SiparisTarihi).ToListAsync());
    }

    /// <summary>Kargo durumunu günceller (AJAX).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumGuncelle(int id, string durum)
    {
        if (!SiparisDurumlari.Tumu.Contains(durum))
            return Json(new { ok = false, mesaj = "Geçersiz durum." });

        var magaza = await MagazaAsync();
        var detay = await Db.SiparisDetaylaris.Include(d => d.Urun)
            .FirstOrDefaultAsync(d => d.SiparisDetayId == id && d.Urun.UreticiId == magaza.UreticiId);
        if (detay is null) return Json(new { ok = false, mesaj = "Sipariş satırı bulunamadı." });
        if (detay.Durum == SiparisDurumlari.IptalEdildi)
            return Json(new { ok = false, mesaj = "İptal edilmiş sipariş güncellenemez." });

        // Satıcı iptal ederse stok geri eklenir
        if (durum == SiparisDurumlari.IptalEdildi) detay.Urun.Stok += detay.Adet;

        detay.Durum = durum;
        await Db.SaveChangesAsync();
        return Json(new { ok = true, mesaj = $"#{detay.SiparisId} durumu: {durum}", durum, renk = SiparisDurumlari.Renk(durum) });
    }
}
