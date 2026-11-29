using PazarYeri.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace PazarYeri.ViewComponents;

/// <summary>Üst menüdeki kategori çubuğu (ana kategoriler + alt kategoriler).</summary>
public class KategoriMenuViewComponent(PazarYeriContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var anaKategoriler = await db.Kategorilers
            .Include(k => k.InverseUstKategori)
            .Where(k => k.UstKategoriId == null)
            .OrderBy(k => k.Ad)
            .ToListAsync();
        return View(anaKategoriler);
    }
}
