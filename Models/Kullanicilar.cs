using System;
using System.Collections.Generic;

namespace PazarYeri.Models;

public partial class Kullanicilar
{
    public int KullaniciId { get; set; }

    public string AdSoyad { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string SifreHash { get; set; } = null!;

    public int RolId { get; set; }

    public bool AktifMi { get; set; }

    public DateTime KayitTarihi { get; set; }

    public virtual ICollection<Adresler> Adreslers { get; set; } = new List<Adresler>();

    public virtual ICollection<Favoriler> Favorilers { get; set; } = new List<Favoriler>();

    public virtual Roller Rol { get; set; } = null!;

    public virtual ICollection<SepetUrunleri> SepetUrunleris { get; set; } = new List<SepetUrunleri>();

    public virtual ICollection<Siparisler> Siparislers { get; set; } = new List<Siparisler>();

    public virtual Ureticiler? Ureticiler { get; set; }

    public virtual ICollection<Yorumlar> Yorumlars { get; set; } = new List<Yorumlar>();
}
