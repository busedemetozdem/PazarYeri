using PazarYeri.Altyapi;
using PazarYeri.Data;
using PazarYeri.Models;
using PazarYeri.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace PazarYeri.Controllers;

[Authorize(Policy = Politikalar.Tuketici)]
public class SepetController(PazarYeriContext db) : Controller
{
    private int KullaniciId => User.KullaniciId()!.Value;

    private Task<List<SepetUrunleri>> SepetiGetirAsync() => db.SepetUrunleris
        .Include(s => s.Urun).ThenInclude(u => u.UrunGorselleris)
        .Include(s => s.Urun).ThenInclude(u => u.Uretici)
        .Include(s => s.Urun).ThenInclude(u => u.Marka)
        .Where(s => s.KullaniciId == KullaniciId)
        .OrderBy(s => s.SepetUrunId)
        .ToListAsync();

    private async Task<(int sayi, decimal toplam)> OzetAsync()
    {
        var satirlar = await db.SepetUrunleris.Where(s => s.KullaniciId == KullaniciId)
            .Select(s => new { s.Adet, s.Urun.Fiyat }).ToListAsync();
        return (satirlar.Sum(s => s.Adet), satirlar.Sum(s => s.Adet * s.Fiyat));
    }

    public async Task<IActionResult> Index() => View(await SepetiGetirAsync());

    /// <summary>Menüdeki sepet rozetindeki ürün sayısı (AJAX).</summary>
    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Sayi()
    {
        if (!User.IsInRole(RolAdlari.Tuketici)) return Json(new { sayi = 0 });
        var (sayi, _) = await OzetAsync();
        return Json(new { sayi });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(int urunId, int adet = 1)
    {
        var urun = await db.Urunlers.FirstOrDefaultAsync(u => u.UrunId == urunId
            && u.AktifMi && u.Uretici.OnayliMi && u.Uretici.Kullanici.AktifMi);
        if (urun is null) return Json(new { ok = false, mesaj = "Ürün bulunamadı." });
        if (adet < 1) adet = 1;

        var satir = await db.SepetUrunleris.FirstOrDefaultAsync(s => s.KullaniciId == KullaniciId && s.UrunId == urunId);
        var yeniAdet = (satir?.Adet ?? 0) + adet;
        if (yeniAdet > urun.Stok)
            return Json(new { ok = false, mesaj = urun.Stok == 0 ? "Bu ürün stokta yok." : $"Stokta yalnızca {urun.Stok} adet var." });

        if (satir is null)
            db.SepetUrunleris.Add(new SepetUrunleri { KullaniciId = KullaniciId, UrunId = urunId, Adet = yeniAdet });
        else
            satir.Adet = yeniAdet;

        await db.SaveChangesAsync();
        var (sayi, _) = await OzetAsync();
        return Json(new { ok = true, mesaj = "Ürün sepete eklendi.", sayi });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Guncelle(int id, int adet)
    {
        var satir = await db.SepetUrunleris.Include(s => s.Urun)
            .FirstOrDefaultAsync(s => s.SepetUrunId == id && s.KullaniciId == KullaniciId);
        if (satir is null) return Json(new { ok = false, mesaj = "Sepet satırı bulunamadı." });

        string? mesaj = null;
        if (adet < 1) adet = 1;
        if (adet > satir.Urun.Stok)
        {
            adet = Math.Max(1, satir.Urun.Stok);
            mesaj = $"Stokta yalnızca {satir.Urun.Stok} adet var.";
        }
        satir.Adet = adet;
        await db.SaveChangesAsync();

        var (sayi, toplam) = await OzetAsync();
        return Json(new { ok = true, mesaj, adet, satirToplam = Para.TL(adet * satir.Urun.Fiyat), toplam = Para.TL(toplam), sayi });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var satir = await db.SepetUrunleris.FirstOrDefaultAsync(s => s.SepetUrunId == id && s.KullaniciId == KullaniciId);
        if (satir is not null)
        {
            db.SepetUrunleris.Remove(satir);
            await db.SaveChangesAsync();
        }
        var (sayi, toplam) = await OzetAsync();
        return Json(new { ok = true, toplam = Para.TL(toplam), sayi });
    }

    [HttpGet]
    public async Task<IActionResult> Odeme()
    {
        var vm = new OdemeVM
        {
            Sepet = await SepetiGetirAsync(),
            Adresler = await db.Adreslers.Where(a => a.KullaniciId == KullaniciId).ToListAsync()
        };
        if (vm.Sepet.Count == 0) return RedirectToAction(nameof(Index));
        vm.AdresId = vm.Adresler.FirstOrDefault()?.AdresId;
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Odeme(OdemeVM vm)
    {
        var sepet = await SepetiGetirAsync();
        if (sepet.Count == 0) return RedirectToAction(nameof(Index));

        var adresGecerli = vm.AdresId.HasValue &&
            await db.Adreslers.AnyAsync(a => a.AdresId == vm.AdresId && a.KullaniciId == KullaniciId);
        if (!adresGecerli) ModelState.AddModelError(nameof(vm.AdresId), "Geçerli bir teslimat adresi seçin.");

        foreach (var s in sepet)
        {
            if (!s.Urun.AktifMi) ModelState.AddModelError("", $"\"{s.Urun.Ad}\" artık satışta değil, sepetten çıkarın.");
            else if (s.Adet > s.Urun.Stok) ModelState.AddModelError("", $"\"{s.Urun.Ad}\" için stokta yalnızca {s.Urun.Stok} adet var.");
        }

        if (!ModelState.IsValid)
        {
            vm.Sepet = sepet;
            vm.Adresler = await db.Adreslers.Where(a => a.KullaniciId == KullaniciId).ToListAsync();
            return View(vm);
        }

        await using var tx = await db.Database.BeginTransactionAsync();

        var siparis = new Siparisler
        {
            KullaniciId = KullaniciId,
            AdresId = vm.AdresId!.Value,
            SiparisTarihi = DateTime.Now,
            ToplamTutar = sepet.Sum(s => s.Adet * s.Urun.Fiyat)
        };
        foreach (var s in sepet)
        {
            siparis.SiparisDetaylaris.Add(new SiparisDetaylari
            {
                UrunId = s.UrunId,
                Adet = s.Adet,
                BirimFiyat = s.Urun.Fiyat,
                Durum = SiparisDurumlari.Hazirlaniyor
            });
            s.Urun.Stok -= s.Adet;
        }
        db.Siparislers.Add(siparis);
        db.SepetUrunleris.RemoveRange(sepet);

        await db.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["Basari"] = $"Siparişiniz alındı! Sipariş no: #{siparis.SiparisId}";
        return RedirectToAction("Detay", "Siparis", new { id = siparis.SiparisId });
    }
}
