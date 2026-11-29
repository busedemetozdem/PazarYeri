using System.Diagnostics;
using PazarYeri.Altyapi;
using PazarYeri.Data;
using PazarYeri.Models;
using PazarYeri.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace PazarYeri.Controllers;

public class HomeController(PazarYeriContext db) : Controller
{
    /// <summary>Sadece satışta olan, onaylı ve aktif satıcılara ait ürünler vitrinde görünür.</summary>
    private IQueryable<Urunler> VitrinUrunleri() => db.Urunlers
        .Where(u => u.AktifMi && u.Uretici.OnayliMi && u.Uretici.Kullanici.AktifMi);

    public async Task<IActionResult> Index(int? kategoriId, int? markaId, string? q, string? sirala)
    {
        var sorgu = VitrinUrunleri()
            .Include(u => u.Marka)
            .Include(u => u.Uretici)
            .Include(u => u.UrunGorselleris)
            .Include(u => u.Yorumlars)
            .AsQueryable();

        if (kategoriId.HasValue)
        {
            // Üst kategori seçilirse alt kategorilerdeki ürünler de listelenir
            var altlar = await db.Kategorilers.Where(k => k.UstKategoriId == kategoriId)
                .Select(k => k.KategoriId).ToListAsync();
            altlar.Add(kategoriId.Value);
            sorgu = sorgu.Where(u => altlar.Contains(u.KategoriId));
        }
        if (markaId.HasValue)
            sorgu = sorgu.Where(u => u.MarkaId == markaId);
        if (!string.IsNullOrWhiteSpace(q))
            sorgu = sorgu.Where(u => EF.Functions.Like(u.Ad, $"%{q.Trim()}%") || EF.Functions.Like(u.Marka.Ad, $"%{q.Trim()}%"));

        var urunler = await sorgu.ToListAsync();

        // SQLite decimal sıralamayı desteklemediği için sıralama bellekte yapılır
        urunler = sirala switch
        {
            "fiyat-artan" => urunler.OrderBy(u => u.Fiyat).ToList(),
            "fiyat-azalan" => urunler.OrderByDescending(u => u.Fiyat).ToList(),
            "puan" => urunler.OrderByDescending(u => u.Yorumlars.Count == 0 ? 0 : u.Yorumlars.Average(y => y.Puan)).ToList(),
            _ => urunler.OrderByDescending(u => u.EklenmeTarihi).ToList()
        };

        var vm = new VitrinVM
        {
            Urunler = urunler,
            Kategoriler = await db.Kategorilers.OrderBy(k => k.Ad).ToListAsync(),
            Markalar = await db.Markalars.OrderBy(m => m.Ad).ToListAsync(),
            KategoriId = kategoriId,
            MarkaId = markaId,
            Q = q,
            Sirala = sirala
        };

        if (User.IsInRole(RolAdlari.Tuketici))
        {
            var id = User.KullaniciId();
            vm.FavoriIdleri = (await db.Favorilers.Where(f => f.KullaniciId == id)
                .Select(f => f.UrunId).ToListAsync()).ToHashSet();
        }

        // AJAX ile filtreleme yapılıyorsa sadece ürün kartları döner
        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return PartialView("_UrunKartlari", vm);

        return View(vm);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var urun = await VitrinUrunleri()
            .Include(u => u.Marka)
            .Include(u => u.Kategori).ThenInclude(k => k.UstKategori)
            .Include(u => u.Uretici)
            .Include(u => u.UrunGorselleris)
            .Include(u => u.Yorumlars).ThenInclude(y => y.Kullanici)
            .FirstOrDefaultAsync(u => u.UrunId == id);

        if (urun is null) return NotFound();

        var vm = new UrunDetayVM
        {
            Urun = urun,
            OrtalamaPuan = urun.Yorumlars.Count == 0 ? 0 : urun.Yorumlars.Average(y => y.Puan)
        };

        if (User.IsInRole(RolAdlari.Tuketici))
        {
            var kid = User.KullaniciId();
            vm.FavorideMi = await db.Favorilers.AnyAsync(f => f.KullaniciId == kid && f.UrunId == id);
            vm.YorumYapabilir = !urun.Yorumlars.Any(y => y.KullaniciId == kid);
        }

        return View(vm);
    }

    /// <summary>Üst menüdeki arama kutusu için canlı öneri (AJAX, JSON döner).</summary>
    [HttpGet]
    public async Task<IActionResult> Ara(string q)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2) return Json(Array.Empty<object>());

        var sonuc = await VitrinUrunleri()
            .Where(u => EF.Functions.Like(u.Ad, $"%{q.Trim()}%") || EF.Functions.Like(u.Marka.Ad, $"%{q.Trim()}%"))
            .OrderBy(u => u.Ad)
            .Take(8)
            .Select(u => new
            {
                id = u.UrunId,
                ad = u.Ad,
                marka = u.Marka.Ad,
                fiyat = u.Fiyat,
                gorsel = u.UrunGorselleris.OrderByDescending(g => g.AnaGorselMi).Select(g => g.Url).FirstOrDefault()
            })
            .ToListAsync();

        return Json(sonuc.Select(s => new { s.id, s.ad, s.marka, fiyat = Para.TL(s.fiyat), s.gorsel }));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
