using System;
using System.Collections.Generic;

namespace PazarYeri.Models;

public partial class Urunler
{
    public int UrunId { get; set; }

    public int UreticiId { get; set; }

    public int KategoriId { get; set; }

    public int MarkaId { get; set; }

    public string Ad { get; set; } = null!;

    public string? Aciklama { get; set; }

    public decimal Fiyat { get; set; }

    public int Stok { get; set; }

    public bool AktifMi { get; set; }

    public DateTime EklenmeTarihi { get; set; }

    public virtual ICollection<Favoriler> Favorilers { get; set; } = new List<Favoriler>();

    public virtual Kategoriler Kategori { get; set; } = null!;

    public virtual Markalar Marka { get; set; } = null!;

    public virtual ICollection<SepetUrunleri> SepetUrunleris { get; set; } = new List<SepetUrunleri>();

    public virtual ICollection<SiparisDetaylari> SiparisDetaylaris { get; set; } = new List<SiparisDetaylari>();

    public virtual Ureticiler Uretici { get; set; } = null!;

    public virtual ICollection<UrunGorselleri> UrunGorselleris { get; set; } = new List<UrunGorselleri>();

    public virtual ICollection<Yorumlar> Yorumlars { get; set; } = new List<Yorumlar>();
}
