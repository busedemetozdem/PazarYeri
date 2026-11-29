using System.Security.Claims;
using PazarYeri.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace PazarYeri.Altyapi;

/// <summary>Veritabanındaki Roller tablosundaki rol adları.</summary>
public static class RolAdlari
{
    public const string Admin = "Admin";
    public const string Uretici = "Uretici";
    public const string Tuketici = "Tuketici";
}

/// <summary>Program.cs içinde tanımlanan yetkilendirme policy adları.</summary>
public static class Politikalar
{
    public const string Admin = "AdminPolicy";
    public const string Uretici = "UreticiPolicy";
    public const string OnayliUretici = "OnayliUreticiPolicy";
    public const string Tuketici = "TuketiciPolicy";
}

/// <summary>Üreticinin mağazası admin tarafından onaylanmış olmalı.</summary>
public class OnayliUreticiRequirement : IAuthorizationRequirement { }

public class OnayliUreticiHandler(PazarYeriContext db) : AuthorizationHandler<OnayliUreticiRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context, OnayliUreticiRequirement requirement)
    {
        var id = context.User.KullaniciId();
        if (id is null) return;

        var onayli = await db.Ureticilers.AnyAsync(u => u.KullaniciId == id && u.OnayliMi);
        if (onayli) context.Succeed(requirement);
    }
}

public static class ClaimsPrincipalUzantilari
{
    public static int? KullaniciId(this ClaimsPrincipal user)
    {
        var deger = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(deger, out var id) ? id : null;
    }
}
