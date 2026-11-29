using System.Globalization;
using PazarYeri.Altyapi;
using PazarYeri.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();

// Veritabanı (Database First: PazarYeri.db, Database/PazarYeriDB_SQLite.sql script'inden oluşturulur)
builder.Services.AddDbContext<PazarYeriContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("PazarYeri"),
        s => s.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

// AJAX isteklerinde anti-forgery token header ile gönderilir
builder.Services.AddAntiforgery(o => o.HeaderName = "RequestVerificationToken");

// Authentication: Cookie tabanlı oturum
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Hesap/Giris";
        o.LogoutPath = "/Hesap/Cikis";
        o.AccessDeniedPath = "/Hesap/YetkisizErisim";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        // Admin bir kullanıcıyı pasif yaparsa açık oturumu da hemen sonlanır
        o.Events.OnValidatePrincipal = async ctx =>
        {
            var id = ctx.Principal?.KullaniciId();
            var db = ctx.HttpContext.RequestServices.GetRequiredService<PazarYeriContext>();
            if (id is null || !await db.Kullanicilars.AnyAsync(k => k.KullaniciId == id && k.AktifMi))
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

// Authorization: rol ve policy tabanlı yetkilendirme
builder.Services.AddScoped<IAuthorizationHandler, OnayliUreticiHandler>();
builder.Services.AddAuthorization(o =>
{
    o.AddPolicy(Politikalar.Admin, p => p.RequireRole(RolAdlari.Admin));
    o.AddPolicy(Politikalar.Tuketici, p => p.RequireRole(RolAdlari.Tuketici));
    o.AddPolicy(Politikalar.Uretici, p => p.RequireRole(RolAdlari.Uretici));
    // Ürün ekleyip satış yapabilmek için admin onayı gerekir (veritabanından kontrol edilir)
    o.AddPolicy(Politikalar.OnayliUretici, p => p
        .RequireRole(RolAdlari.Uretici)
        .AddRequirements(new OnayliUreticiRequirement()));
});

var app = builder.Build();

// Fiyat gibi ondalıklı değerler formlardan "1299.90" biçiminde gelsin
var kultur = new CultureInfo("en-US");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(kultur),
    SupportedCultures = [kultur],
    SupportedUICultures = [kultur]
});

// Demo kullanıcılar ve ürünler (veritabanı boşsa)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PazarYeriContext>();
    await VeriTohumu.YukleAsync(db, app.Environment.WebRootPath);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // yüklenen ürün görselleri (wwwroot/uploads)
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
