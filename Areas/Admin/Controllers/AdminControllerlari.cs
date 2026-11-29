using PazarYeri.Altyapi;
using PazarYeri.Data;
using PazarYeri.Models;
using PazarYeri.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace PazarYeri.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Policy = Politikalar.Admin)]
public class PanelController(PazarYeriContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var tutarlar = await db.SiparisDetaylaris
            .Where(d => d.Durum != SiparisDurumlari.IptalEdildi)
            .Select(d => new { d.Adet, d.BirimFiyat }).ToListAsync();

        return View(new AdminPanelVM
        {
            KullaniciSayisi = await db.Kullanicilars.CountAsync(),
            TuketiciSayisi = await db.Kullanicilars.CountAsync(k => k.Rol.Ad == RolAdlari.Tuketici),
            UreticiSayisi = await db.Ureticilers.CountAsync(),
            OnayBekleyen = await db.Ureticilers.CountAsync(u => !u.OnayliMi),
            UrunSayisi = await db.Urunlers.CountAsync(),
            SiparisSayisi = await db.Siparislers.CountAsync(),
            ToplamCiro = tutarlar.Sum(t => t.Adet * t.BirimFiyat),
            SonSiparisler = await db.Siparislers.Include(s => s.Kullanici)
                .OrderByDescending(s => s.SiparisTarihi).Take(5).ToListAsync()
        });
    }
}

/// <summary>Satıcı (üretici) başvurularını onaylama.</summary>
[Area("Admin"), Authorize(Policy = Politikalar.Admin)]
public class UreticiController(PazarYeriContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.Ureticilers
        .Include(u => u.Kullanici).Include(u => u.Urunlers)
        .OrderBy(u => u.OnayliMi).ThenBy(u => u.MagazaAdi)
        .ToListAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> OnayDegistir(int id)
    {
        var u = await db.Ureticilers.FindAsync(id);
        if (u is null) return Json(new { ok = false, mesaj = "Satıcı bulunamadı." });
        u.OnayliMi = !u.OnayliMi;
        await db.SaveChangesAsync();
        return Json(new { ok = true, onayli = u.OnayliMi, mesaj = u.OnayliMi ? $"{u.MagazaAdi} onaylandı." : $"{u.MagazaAdi} onayı kaldırıldı." });
    }
}

[Area("Admin"), Authorize(Policy = Politikalar.Admin)]
public class KullaniciController(PazarYeriContext db) : Controller
{
    public async Task<IActionResult> Index(string? rol, string? q)
    {
        var sorgu = db.Kullanicilars.Include(k => k.Rol).Include(k => k.Ureticiler).AsQueryable();
        if (!string.IsNullOrEmpty(rol)) sorgu = sorgu.Where(k => k.Rol.Ad == rol);
        if (!string.IsNullOrWhiteSpace(q))
            sorgu = sorgu.Where(k => EF.Functions.Like(k.AdSoyad, $"%{q.Trim()}%") || EF.Functions.Like(k.Email, $"%{q.Trim()}%"));

        ViewBag.Rol = rol;
        ViewBag.Q = q;
        return View(await sorgu.OrderByDescending(k => k.KayitTarihi).ToListAsync());
    }

    /// <summary>Kullanıcıyı aktif / pasif yapar (AJAX). Pasif kullanıcı giriş yapamaz.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AktiflikDegistir(int id)
    {
        if (id == User.KullaniciId()) return Json(new { ok = false, mesaj = "Kendi hesabınızı pasif yapamazsınız." });

        var k = await db.Kullanicilars.FindAsync(id);
        if (k is null) return Json(new { ok = false, mesaj = "Kullanıcı bulunamadı." });
        k.AktifMi = !k.AktifMi;
        await db.SaveChangesAsync();
        return Json(new { ok = true, aktif = k.AktifMi, mesaj = k.AktifMi ? $"{k.AdSoyad} aktif edildi." : $"{k.AdSoyad} pasif yapıldı." });
    }
}

[Area("Admin"), Authorize(Policy = Politikalar.Admin)]
public class KategoriController(PazarYeriContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.Kategorilers
        .Include(k => k.UstKategori).Include(k => k.Urunlers).Include(k => k.InverseUstKategori)
        .OrderBy(k => k.UstKategoriId ?? k.KategoriId).ThenBy(k => k.UstKategoriId).ThenBy(k => k.Ad)
        .ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Ekle() => View("Form", await ListeAsync(new KategoriVM()));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(KategoriVM vm)
    {
        if (!ModelState.IsValid) return View("Form", await ListeAsync(vm));
        db.Kategorilers.Add(new Kategoriler { Ad = vm.Ad.Trim(), UstKategoriId = vm.UstKategoriId });
        await db.SaveChangesAsync();
        TempData["Basari"] = "Kategori eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var k = await db.Kategorilers.FindAsync(id);
        if (k is null) return NotFound();
        return View("Form", await ListeAsync(new KategoriVM { KategoriId = k.KategoriId, Ad = k.Ad, UstKategoriId = k.UstKategoriId }));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, KategoriVM vm)
    {
        var k = await db.Kategorilers.FindAsync(id);
        if (k is null) return NotFound();
        if (vm.UstKategoriId == id) ModelState.AddModelError(nameof(vm.UstKategoriId), "Kategori kendisinin üst kategorisi olamaz.");
        if (!ModelState.IsValid) { vm.KategoriId = id; return View("Form", await ListeAsync(vm)); }

        k.Ad = vm.Ad.Trim();
        k.UstKategoriId = vm.UstKategoriId;
        await db.SaveChangesAsync();
        TempData["Basari"] = "Kategori güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var k = await db.Kategorilers.Include(x => x.Urunlers).Include(x => x.InverseUstKategori)
            .FirstOrDefaultAsync(x => x.KategoriId == id);
        if (k is null) return NotFound();
        if (k.Urunlers.Count > 0 || k.InverseUstKategori.Count > 0)
        {
            TempData["Hata"] = $"\"{k.Ad}\" silinemez: içinde ürün veya alt kategori var.";
            return RedirectToAction(nameof(Index));
        }
        db.Kategorilers.Remove(k);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Kategori silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<KategoriVM> ListeAsync(KategoriVM vm)
    {
        // Sadece ana kategoriler üst kategori olarak seçilebilir (2 seviye)
        vm.UstKategoriListesi = await db.Kategorilers
            .Where(k => k.UstKategoriId == null && k.KategoriId != vm.KategoriId)
            .OrderBy(k => k.Ad)
            .Select(k => new SelectListItem(k.Ad, k.KategoriId.ToString()))
            .ToListAsync();
        return vm;
    }
}

[Area("Admin"), Authorize(Policy = Politikalar.Admin)]
public class MarkaController(PazarYeriContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Markalars.Include(m => m.Urunlers).OrderBy(m => m.Ad).ToListAsync());

    [HttpGet]
    public IActionResult Ekle() => View("Form", new MarkaVM());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(MarkaVM vm)
    {
        if (await db.Markalars.AnyAsync(m => m.Ad == vm.Ad.Trim()))
            ModelState.AddModelError(nameof(vm.Ad), "Bu marka zaten var.");
        if (!ModelState.IsValid) return View("Form", vm);

        db.Markalars.Add(new Markalar { Ad = vm.Ad.Trim() });
        await db.SaveChangesAsync();
        TempData["Basari"] = "Marka eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var m = await db.Markalars.FindAsync(id);
        if (m is null) return NotFound();
        return View("Form", new MarkaVM { MarkaId = m.MarkaId, Ad = m.Ad });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, MarkaVM vm)
    {
        var m = await db.Markalars.FindAsync(id);
        if (m is null) return NotFound();
        if (await db.Markalars.AnyAsync(x => x.Ad == vm.Ad.Trim() && x.MarkaId != id))
            ModelState.AddModelError(nameof(vm.Ad), "Bu marka zaten var.");
        if (!ModelState.IsValid) { vm.MarkaId = id; return View("Form", vm); }

        m.Ad = vm.Ad.Trim();
        await db.SaveChangesAsync();
        TempData["Basari"] = "Marka güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var m = await db.Markalars.Include(x => x.Urunlers).FirstOrDefaultAsync(x => x.MarkaId == id);
        if (m is null) return NotFound();
        if (m.Urunlers.Count > 0)
        {
            TempData["Hata"] = $"\"{m.Ad}\" silinemez: bu markaya ait {m.Urunlers.Count} ürün var.";
            return RedirectToAction(nameof(Index));
        }
        db.Markalars.Remove(m);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Marka silindi.";
        return RedirectToAction(nameof(Index));
    }
}

[Area("Admin"), Authorize(Policy = Politikalar.Admin)]
public class SiparisController(PazarYeriContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.Siparislers
        .Include(s => s.Kullanici)
        .Include(s => s.Adres)
        .Include(s => s.SiparisDetaylaris).ThenInclude(d => d.Urun).ThenInclude(u => u.Uretici)
        .OrderByDescending(s => s.SiparisTarihi)
        .ToListAsync());
}
