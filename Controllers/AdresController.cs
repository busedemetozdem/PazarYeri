using PazarYeri.Altyapi;
using PazarYeri.Data;
using PazarYeri.Models;
using PazarYeri.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace PazarYeri.Controllers;

/// <summary>Tüketicinin teslimat adresleri: klasik CRUD.</summary>
[Authorize(Policy = Politikalar.Tuketici)]
public class AdresController(PazarYeriContext db) : Controller
{
    private int KullaniciId => User.KullaniciId()!.Value;

    public async Task<IActionResult> Index() =>
        View(await db.Adreslers.Where(a => a.KullaniciId == KullaniciId).OrderBy(a => a.AdresId).ToListAsync());

    [HttpGet]
    public IActionResult Ekle(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View("Form", new AdresVM());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AdresVM vm, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View("Form", vm);
        }

        db.Adreslers.Add(new Adresler
        {
            KullaniciId = KullaniciId,
            Baslik = vm.Baslik, Il = vm.Il, Ilce = vm.Ilce, AcikAdres = vm.AcikAdres
        });
        await db.SaveChangesAsync();
        TempData["Basari"] = "Adres eklendi.";

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var a = await db.Adreslers.FirstOrDefaultAsync(x => x.AdresId == id && x.KullaniciId == KullaniciId);
        if (a is null) return NotFound();
        return View("Form", new AdresVM { AdresId = a.AdresId, Baslik = a.Baslik, Il = a.Il, Ilce = a.Ilce, AcikAdres = a.AcikAdres });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AdresVM vm)
    {
        var a = await db.Adreslers.FirstOrDefaultAsync(x => x.AdresId == id && x.KullaniciId == KullaniciId);
        if (a is null) return NotFound();
        if (!ModelState.IsValid) return View("Form", vm);

        a.Baslik = vm.Baslik; a.Il = vm.Il; a.Ilce = vm.Ilce; a.AcikAdres = vm.AcikAdres;
        await db.SaveChangesAsync();
        TempData["Basari"] = "Adres güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var a = await db.Adreslers.FirstOrDefaultAsync(x => x.AdresId == id && x.KullaniciId == KullaniciId);
        if (a is null) return NotFound();

        if (await db.Siparislers.AnyAsync(s => s.AdresId == id))
        {
            TempData["Hata"] = "Bu adres bir siparişte kullanıldığı için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        db.Adreslers.Remove(a);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Adres silindi.";
        return RedirectToAction(nameof(Index));
    }
}
