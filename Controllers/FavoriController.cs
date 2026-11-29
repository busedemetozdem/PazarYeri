using PazarYeri.Altyapi;
using PazarYeri.Data;
using PazarYeri.Models;
using PazarYeri.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace PazarYeri.Controllers;

[Authorize(Policy = Politikalar.Tuketici)]
public class FavoriController(PazarYeriContext db) : Controller
{
    private int KullaniciId => User.KullaniciId()!.Value;

    public async Task<IActionResult> Index()
    {
        var favoriler = await db.Favorilers
            .Include(f => f.Urun).ThenInclude(u => u.UrunGorselleris)
            .Include(f => f.Urun).ThenInclude(u => u.Marka)
            .Where(f => f.KullaniciId == KullaniciId)
            .OrderByDescending(f => f.EklenmeTarihi)
            .ToListAsync();
        return View(favoriler);
    }

    /// <summary>Kalp ikonuna tıklanınca favoriye ekler / çıkarır (AJAX).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Degistir(int urunId)
    {
        if (!await db.Urunlers.AnyAsync(u => u.UrunId == urunId))
            return Json(new { ok = false, mesaj = "Ürün bulunamadı." });

        var favori = await db.Favorilers.FirstOrDefaultAsync(f => f.KullaniciId == KullaniciId && f.UrunId == urunId);
        bool favorideMi;
        if (favori is null)
        {
            db.Favorilers.Add(new Favoriler { KullaniciId = KullaniciId, UrunId = urunId, EklenmeTarihi = DateTime.Now });
            favorideMi = true;
        }
        else
        {
            db.Favorilers.Remove(favori);
            favorideMi = false;
        }
        await db.SaveChangesAsync();
        return Json(new { ok = true, favorideMi, mesaj = favorideMi ? "Favorilere eklendi." : "Favorilerden çıkarıldı." });
    }
}

[Authorize(Policy = Politikalar.Tuketici)]
public class YorumController(PazarYeriContext db) : Controller
{
    /// <summary>Ürün sayfasından AJAX ile yorum ekler, eklenen yorumun HTML'ini döner.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(YorumVM vm)
    {
        var kid = User.KullaniciId()!.Value;
        if (!ModelState.IsValid)
            return BadRequest(new { mesaj = "Lütfen 1-5 arasında bir puan seçin." });
        if (!await db.Urunlers.AnyAsync(u => u.UrunId == vm.UrunId))
            return NotFound(new { mesaj = "Ürün bulunamadı." });
        if (await db.Yorumlars.AnyAsync(y => y.UrunId == vm.UrunId && y.KullaniciId == kid))
            return BadRequest(new { mesaj = "Bu ürüne zaten yorum yaptınız." });

        var yorum = new Yorumlar
        {
            UrunId = vm.UrunId, KullaniciId = kid, Puan = vm.Puan,
            Metin = string.IsNullOrWhiteSpace(vm.Metin) ? null : vm.Metin.Trim(),
            Tarih = DateTime.Now
        };
        db.Yorumlars.Add(yorum);
        await db.SaveChangesAsync();

        yorum.Kullanici = (await db.Kullanicilars.FindAsync(kid))!;
        return PartialView("_Yorum", yorum);
    }
}
