using PazarYeri.Altyapi;
using PazarYeri.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace PazarYeri.Controllers;

[Authorize(Policy = Politikalar.Tuketici)]
public class SiparisController(PazarYeriContext db) : Controller
{
    private int KullaniciId => User.KullaniciId()!.Value;

    public async Task<IActionResult> Index()
    {
        var siparisler = await db.Siparislers
            .Include(s => s.SiparisDetaylaris).ThenInclude(d => d.Urun).ThenInclude(u => u.UrunGorselleris)
            .Where(s => s.KullaniciId == KullaniciId)
            .OrderByDescending(s => s.SiparisTarihi)
            .ToListAsync();
        return View(siparisler);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var siparis = await db.Siparislers
            .Include(s => s.Adres)
            .Include(s => s.SiparisDetaylaris).ThenInclude(d => d.Urun).ThenInclude(u => u.UrunGorselleris)
            .Include(s => s.SiparisDetaylaris).ThenInclude(d => d.Urun).ThenInclude(u => u.Uretici)
            .FirstOrDefaultAsync(s => s.SiparisId == id && s.KullaniciId == KullaniciId);
        if (siparis is null) return NotFound();
        return View(siparis);
    }

    /// <summary>Henüz kargoya verilmemiş bir satırı müşteri iptal edebilir; stok geri eklenir.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SatirIptal(int id)
    {
        var detay = await db.SiparisDetaylaris.Include(d => d.Siparis).Include(d => d.Urun)
            .FirstOrDefaultAsync(d => d.SiparisDetayId == id && d.Siparis.KullaniciId == KullaniciId);
        if (detay is null) return Json(new { ok = false, mesaj = "Sipariş satırı bulunamadı." });
        if (detay.Durum != SiparisDurumlari.Hazirlaniyor)
            return Json(new { ok = false, mesaj = "Sadece hazırlanmakta olan ürünler iptal edilebilir." });

        detay.Durum = SiparisDurumlari.IptalEdildi;
        detay.Urun.Stok += detay.Adet;
        await db.SaveChangesAsync();
        return Json(new { ok = true, durum = detay.Durum, renk = SiparisDurumlari.Renk(detay.Durum) });
    }
}
