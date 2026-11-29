using System.Globalization;

namespace PazarYeri.Altyapi;

public static class Para
{
    private static readonly CultureInfo Tr = new("tr-TR");

    /// <summary>1299.9 → "1.299,90 TL"</summary>
    public static string TL(decimal tutar) => tutar.ToString("N2", Tr) + " TL";
}

public static class Tarih
{
    private static readonly CultureInfo Tr = new("tr-TR");

    public static string Goster(DateTime t) => t.ToString("dd MMMM yyyy HH:mm", Tr);
}

public static class SiparisDurumlari
{
    public const string Hazirlaniyor = "Hazırlanıyor";
    public const string KargoyaVerildi = "Kargoya Verildi";
    public const string TeslimEdildi = "Teslim Edildi";
    public const string IptalEdildi = "İptal Edildi";

    public static readonly string[] Tumu = [Hazirlaniyor, KargoyaVerildi, TeslimEdildi, IptalEdildi];

    public static string Renk(string durum) => durum switch
    {
        KargoyaVerildi => "info",
        TeslimEdildi => "success",
        IptalEdildi => "danger",
        _ => "warning"
    };
}

public static class GorunumYardimcilari
{
    /// <summary>Ürünün ana görselinin adresi (yoksa null).</summary>
    public static string? AnaGorsel(this PazarYeri.Models.Urunler u) =>
        u.UrunGorselleris.OrderByDescending(g => g.AnaGorselMi).ThenBy(g => g.GorselId).FirstOrDefault()?.Url;

    public static double OrtalamaPuan(this PazarYeri.Models.Urunler u) =>
        u.Yorumlars.Count == 0 ? 0 : u.Yorumlars.Average(y => y.Puan);

    /// <summary>Puanı yıldız ikonları olarak verir: 4.5 → ★★★★½</summary>
    public static Microsoft.AspNetCore.Html.IHtmlContent Yildizlar(double puan)
    {
        var sb = new System.Text.StringBuilder("<span class=\"yildizlar\">");
        for (var i = 1; i <= 5; i++)
        {
            var ikon = puan >= i ? "bi-star-fill" : puan >= i - 0.5 ? "bi-star-half" : "bi-star";
            sb.Append($"<i class=\"bi {ikon}\"></i>");
        }
        sb.Append("</span>");
        return new Microsoft.AspNetCore.Html.HtmlString(sb.ToString());
    }
}
