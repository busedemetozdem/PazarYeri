using System.Security.Claims;
using PazarYeri.Altyapi;
using PazarYeri.Data;
using PazarYeri.Models;
using PazarYeri.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace PazarYeri.Controllers;

public class HesapController(PazarYeriContext db) : Controller
{
    private readonly PasswordHasher<Kullanicilar> _hasher = new();

    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new GirisVM { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisVM vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var email = vm.Email.Trim().ToLowerInvariant();
        var kullanici = await db.Kullanicilars.Include(k => k.Rol)
            .FirstOrDefaultAsync(k => k.Email == email);

        if (kullanici is null ||
            _hasher.VerifyHashedPassword(kullanici, kullanici.SifreHash, vm.Sifre) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "E-posta veya şifre hatalı.");
            return View(vm);
        }
        if (!kullanici.AktifMi)
        {
            ModelState.AddModelError("", "Hesabınız yönetici tarafından pasif yapılmıştır.");
            return View(vm);
        }

        await OturumAcAsync(kullanici, vm.BeniHatirla);

        if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
            return Redirect(vm.ReturnUrl);

        return kullanici.Rol.Ad switch
        {
            RolAdlari.Admin => RedirectToAction("Index", "Panel", new { area = "Admin" }),
            RolAdlari.Uretici => RedirectToAction("Index", "Panel", new { area = "Uretici" }),
            _ => RedirectToAction("Index", "Home")
        };
    }

    [HttpGet]
    public IActionResult Kayit()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new KayitVM());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitVM vm)
    {
        var email = vm.Email.Trim().ToLowerInvariant();
        if (await db.Kullanicilars.AnyAsync(k => k.Email == email))
            ModelState.AddModelError(nameof(vm.Email), "Bu e-posta zaten kayıtlı.");

        if (!ModelState.IsValid) return View(vm);

        var rol = await db.Rollers.SingleAsync(r => r.Ad == vm.HesapTuru);
        var kullanici = new Kullanicilar
        {
            AdSoyad = vm.AdSoyad.Trim(),
            Email = email,
            RolId = rol.RolId,
            AktifMi = true,
            KayitTarihi = DateTime.Now
        };
        kullanici.SifreHash = _hasher.HashPassword(kullanici, vm.Sifre);
        db.Kullanicilars.Add(kullanici);

        if (vm.HesapTuru == RolAdlari.Uretici)
        {
            db.Ureticilers.Add(new Ureticiler
            {
                Kullanici = kullanici,
                MagazaAdi = vm.MagazaAdi!.Trim(),
                Aciklama = vm.MagazaAciklama,
                OnayliMi = false // admin onaylayana kadar ürün ekleyemez
            });
        }

        await db.SaveChangesAsync();
        kullanici.Rol = rol;
        await OturumAcAsync(kullanici, false);

        if (vm.HesapTuru == RolAdlari.Uretici)
        {
            TempData["Bilgi"] = "Satıcı hesabınız oluşturuldu. Ürün ekleyebilmek için mağazanızın admin tarafından onaylanması gerekiyor.";
            return RedirectToAction("Index", "Panel", new { area = "Uretici" });
        }

        TempData["Basari"] = $"Hoş geldin {kullanici.AdSoyad}! Hesabın oluşturuldu.";
        return RedirectToAction("Index", "Home");
    }

    /// <summary>Kayıt formunda e-postanın kullanılıp kullanılmadığını AJAX ile kontrol eder (Remote validation).</summary>
    [HttpGet]
    public async Task<IActionResult> EmailKontrol(string email)
    {
        var var_mi = await db.Kullanicilars.AnyAsync(k => k.Email == (email ?? "").Trim().ToLower());
        return Json(!var_mi);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Cikis()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    public IActionResult YetkisizErisim() => View();

    private async Task OturumAcAsync(Kullanicilar k, bool kalici)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, k.KullaniciId.ToString()),
            new(ClaimTypes.Name, k.AdSoyad),
            new(ClaimTypes.Email, k.Email),
            new(ClaimTypes.Role, k.Rol.Ad)
        };
        var kimlik = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(kimlik),
            new AuthenticationProperties { IsPersistent = kalici });
    }
}
